using ErrorOr;
using FluentAssertions;
using NSubstitute;
using WmaToMp3.Application.Errors;
using WmaToMp3.Application.Interfaces;
using WmaToMp3.Application.UseCases;
using WmaToMp3.Domain.Errors;
using WmaToMp3.Domain.Models;

namespace WmaToMp3.Application.Tests.UseCases;

public class BatchConvertUseCaseTests
{
    private readonly IEncoderAvailabilityChecker _encoderChecker = Substitute.For<IEncoderAvailabilityChecker>();
    private readonly IAudioFileScanner _scanner = Substitute.For<IAudioFileScanner>();
    private readonly IAudioConverter _converter = Substitute.For<IAudioConverter>();
    private readonly IProgressReporter _reporter = Substitute.For<IProgressReporter>();
    private readonly IFileExistenceChecker _existenceChecker = Substitute.For<IFileExistenceChecker>();

    private BatchConvertUseCase CreateSut() =>
        new(_encoderChecker, _scanner, _converter, _reporter, _existenceChecker);

    private static FilePath MakePath(string v) => FilePath.Create(v).Value;

    private static BatchConversionOptions Mp3Options(string folder = @"C:\Music") =>
        new(MakePath(folder), AudioFormat.Mp3, Mp3Quality.Default, null, false, false);

    private static Task<ErrorOr<List<AudioFile>>> ScanResult(params AudioFile[] files)
    {
        ErrorOr<List<AudioFile>> r = files.ToList();
        return Task.FromResult(r);
    }

    private void SetupScannerSuccess(params AudioFile[] files) =>
        _scanner.ScanAsync(Arg.Any<FilePath>(), Arg.Any<CancellationToken>()).Returns(ScanResult(files));

    private void SetupConverterResult(ConversionResult convResult) =>
        _converter.ConvertAsync(Arg.Any<ConversionRequest>(), Arg.Any<CancellationToken>())
                  .Returns(Task.FromResult<ErrorOr<ConversionResult>>(convResult));

    [Fact]
    public async Task ExecuteAsync_EncoderCheckFails_ReturnsError()
    {
        _encoderChecker.CheckEncoderAvailable().Returns(EncoderErrors.Encoder.NotFound);

        var result = await CreateSut().ExecuteAsync(Mp3Options());

        result.IsError.Should().BeTrue();
        result.FirstError.Should().Be(EncoderErrors.Encoder.NotFound);
    }

    [Fact]
    public async Task ExecuteAsync_ScanFails_ReturnsError()
    {
        _encoderChecker.CheckEncoderAvailable().Returns(Result.Success);
        _scanner.ScanAsync(Arg.Any<FilePath>(), Arg.Any<CancellationToken>())
                .Returns(Task.FromResult<ErrorOr<List<AudioFile>>>(ScanErrors.RootFolder.NotFound));

        var result = await CreateSut().ExecuteAsync(Mp3Options());

        result.IsError.Should().BeTrue();
        result.FirstError.Should().Be(ScanErrors.RootFolder.NotFound);
    }

    [Fact]
    public async Task ExecuteAsync_EmptyFolder_ReturnsSummaryWithZeroCounts()
    {
        _encoderChecker.CheckEncoderAvailable().Returns(Result.Success);
        SetupScannerSuccess();

        var result = await CreateSut().ExecuteAsync(Mp3Options());

        result.IsError.Should().BeFalse();
        result.Value.Should().Be(new BatchSummary(0, 0, 0, 0));
    }

    [Fact]
    public async Task ExecuteAsync_SingleFileSuccess_ReturnsSummary1Converted()
    {
        var audioFile = MakeAudioFile("song");
        var convResult = new ConversionResult(audioFile.SourcePath, audioFile.OutputPath(AudioFormat.Mp3), ConversionOutcome.Converted);

        _encoderChecker.CheckEncoderAvailable().Returns(Result.Success);
        SetupScannerSuccess(audioFile);
        SetupConverterResult(convResult);

        var result = await CreateSut().ExecuteAsync(Mp3Options());

        result.IsError.Should().BeFalse();
        result.Value.TotalFound.Should().Be(1);
        result.Value.Converted.Should().Be(1);
        result.Value.Failed.Should().Be(0);
    }

    [Fact]
    public async Task ExecuteAsync_SingleFileConverterFailure_ReturnsSummary1Failed()
    {
        var audioFile = MakeAudioFile("song");
        var convResult = new ConversionResult(audioFile.SourcePath, null, ConversionOutcome.Failed, "encode error");

        _encoderChecker.CheckEncoderAvailable().Returns(Result.Success);
        SetupScannerSuccess(audioFile);
        SetupConverterResult(convResult);

        var result = await CreateSut().ExecuteAsync(Mp3Options());

        result.IsError.Should().BeFalse();
        result.Value.TotalFound.Should().Be(1);
        result.Value.Converted.Should().Be(0);
        result.Value.Failed.Should().Be(1);
    }

    [Fact]
    public async Task ExecuteAsync_CallsProgressReporter_ForEachFile()
    {
        var audioFile = MakeAudioFile("song");
        var convResult = new ConversionResult(audioFile.SourcePath, audioFile.OutputPath(AudioFormat.Mp3), ConversionOutcome.Converted);

        _encoderChecker.CheckEncoderAvailable().Returns(Result.Success);
        SetupScannerSuccess(audioFile);
        SetupConverterResult(convResult);

        await CreateSut().ExecuteAsync(Mp3Options());

        _reporter.Received(1).Report(convResult);
    }

    // T043: dry-run — IAudioConverter is never called
    [Fact]
    public async Task ExecuteAsync_DryRun_ConverterIsNeverCalled()
    {
        var audioFile = MakeAudioFile("song");

        _encoderChecker.CheckEncoderAvailable().Returns(Result.Success);
        SetupScannerSuccess(audioFile);
        _existenceChecker.FileExists(Arg.Any<FilePath>()).Returns(false);

        var options = new BatchConversionOptions(MakePath(@"C:\Music"), AudioFormat.Mp3, Mp3Quality.Default, null, false, IsDryRun: true);
        await CreateSut().ExecuteAsync(options);

        await _converter.DidNotReceiveWithAnyArgs().ConvertAsync(default!, default);
    }

    // T043: dry-run — WouldConvert for non-existing, WouldSkip for existing
    [Fact]
    public async Task ExecuteAsync_DryRun_ReturnsCorrectOutcomes()
    {
        var file1 = MakeAudioFile("song1");
        var file2 = MakeAudioFile("song2");

        _encoderChecker.CheckEncoderAvailable().Returns(Result.Success);
        SetupScannerSuccess(file1, file2);
        _existenceChecker.FileExists(file1.OutputPath(AudioFormat.Mp3)).Returns(false);
        _existenceChecker.FileExists(file2.OutputPath(AudioFormat.Mp3)).Returns(true);

        var options = new BatchConversionOptions(MakePath(@"C:\Music"), AudioFormat.Mp3, Mp3Quality.Default, null, false, IsDryRun: true);
        var result = await CreateSut().ExecuteAsync(options);

        result.IsError.Should().BeFalse();
        result.Value.TotalFound.Should().Be(2);
        result.Value.Converted.Should().Be(1);
        result.Value.Skipped.Should().Be(1);
        result.Value.Failed.Should().Be(0);
        result.Value.IsDryRun.Should().BeTrue();
    }

    private static AudioFile MakeAudioFile(string stem) =>
        new(
            MakePath($@"C:\Music\{stem}.wma"),
            stem,
            MakePath(@"C:\Music"));
}
