using System.CommandLine.Builder;
using System.CommandLine.Parsing;
using ErrorOr;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using WmaToMp3.Application.Interfaces;
using WmaToMp3.Application.UseCases;
using WmaToMp3.Domain.Models;
using WmaToMp3.Presentation.Commands;

namespace WmaToMp3.Presentation.Tests.Commands;

public class ConvertCommandTests
{
    private static IServiceProvider BuildServiceProvider(
        IBatchConvertUseCase? useCase = null,
        IProgressReporter? reporter = null)
    {
        var services = new ServiceCollection();
        services.AddSingleton(useCase ?? Substitute.For<IBatchConvertUseCase>());
        services.AddSingleton(reporter ?? Substitute.For<IProgressReporter>());
        return services.BuildServiceProvider();
    }

    private static async Task<int> InvokeAsync(IServiceProvider sp, string[] args)
    {
        var cmd = ConvertCommand.Build(sp);
        var parser = new CommandLineBuilder(cmd).UseDefaults().Build();
        return await parser.InvokeAsync(args);
    }

    [Fact]
    public async Task Invoke_MissingSourceFolder_ExitsWithNonZero()
    {
        var exitCode = await InvokeAsync(BuildServiceProvider(), ["--format", "mp3"]);
        exitCode.Should().NotBe(0);
    }

    [Fact]
    public async Task Invoke_MissingFormat_ExitsWithNonZero()
    {
        var exitCode = await InvokeAsync(BuildServiceProvider(), [Directory.GetCurrentDirectory()]);
        exitCode.Should().NotBe(0);
    }

    [Fact]
    public async Task Invoke_InvalidFormat_ExitsWithNonZero()
    {
        var exitCode = await InvokeAsync(BuildServiceProvider(), [Directory.GetCurrentDirectory(), "--format", "ogg"]);
        exitCode.Should().NotBe(0);
    }

    [Fact]
    public async Task Invoke_InvalidBitrate_ExitsWithNonZero()
    {
        var exitCode = await InvokeAsync(BuildServiceProvider(), [Directory.GetCurrentDirectory(), "--format", "mp3", "--bitrate", "999"]);
        exitCode.Should().NotBe(0);
    }

    [Fact]
    public async Task Invoke_ValidMp3Args_InvokesUseCaseWithCorrectOptions()
    {
        BatchConversionOptions? capturedOptions = null;
        var useCase = Substitute.For<IBatchConvertUseCase>();
        useCase.ExecuteAsync(Arg.Do<BatchConversionOptions>(o => capturedOptions = o), Arg.Any<CancellationToken>())
               .Returns(Task.FromResult<ErrorOr<Domain.Models.BatchSummary>>(new Domain.Models.BatchSummary(0, 0, 0, 0)));

        await InvokeAsync(BuildServiceProvider(useCase), [Directory.GetCurrentDirectory(), "--format", "mp3", "--bitrate", "256"]);

        capturedOptions.Should().NotBeNull();
        capturedOptions!.Format.Should().Be(AudioFormat.Mp3);
        capturedOptions.Mp3Quality!.Value.BitrateKbps.Should().Be(256);
        capturedOptions.Overwrite.Should().BeFalse();
        capturedOptions.IsDryRun.Should().BeFalse();
    }

    // T036: FLAC path — no quality flags → FlacQuality(null, null)
    [Fact]
    public async Task Invoke_ValidFlacArgs_InvokesUseCaseWithFlacQuality()
    {
        BatchConversionOptions? capturedOptions = null;
        var useCase = Substitute.For<IBatchConvertUseCase>();
        useCase.ExecuteAsync(Arg.Do<BatchConversionOptions>(o => capturedOptions = o), Arg.Any<CancellationToken>())
               .Returns(Task.FromResult<ErrorOr<Domain.Models.BatchSummary>>(new Domain.Models.BatchSummary(0, 0, 0, 0)));

        await InvokeAsync(BuildServiceProvider(useCase), [Directory.GetCurrentDirectory(), "--format", "flac"]);

        capturedOptions.Should().NotBeNull();
        capturedOptions!.Format.Should().Be(AudioFormat.Flac);
        capturedOptions.FlacQuality.Should().NotBeNull();
        capturedOptions.FlacQuality!.Value.SampleRateHz.Should().BeNull();
        capturedOptions.FlacQuality.Value.BitDepth.Should().BeNull();
    }

    // T036: FLAC path — with --sample-rate and --bit-depth
    [Fact]
    public async Task Invoke_FlacWithQualityFlags_InvokesUseCaseWithCorrectFlacQuality()
    {
        BatchConversionOptions? capturedOptions = null;
        var useCase = Substitute.For<IBatchConvertUseCase>();
        useCase.ExecuteAsync(Arg.Do<BatchConversionOptions>(o => capturedOptions = o), Arg.Any<CancellationToken>())
               .Returns(Task.FromResult<ErrorOr<Domain.Models.BatchSummary>>(new Domain.Models.BatchSummary(0, 0, 0, 0)));

        await InvokeAsync(BuildServiceProvider(useCase), [Directory.GetCurrentDirectory(), "--format", "flac", "--sample-rate", "48000", "--bit-depth", "24"]);

        capturedOptions.Should().NotBeNull();
        capturedOptions!.FlacQuality!.Value.SampleRateHz.Should().Be(48000);
        capturedOptions.FlacQuality.Value.BitDepth.Should().Be(24);
    }

    // T036: V-007 — --sample-rate with --format mp3 → exit code 2
    [Fact]
    public async Task Invoke_SampleRateWithMp3Format_ExitsWithNonZero()
    {
        var exitCode = await InvokeAsync(BuildServiceProvider(), [Directory.GetCurrentDirectory(), "--format", "mp3", "--sample-rate", "48000"]);
        exitCode.Should().NotBe(0);
    }

    // T036: V-009 — --bit-depth with --format mp3 → exit code 2
    [Fact]
    public async Task Invoke_BitDepthWithMp3Format_ExitsWithNonZero()
    {
        var exitCode = await InvokeAsync(BuildServiceProvider(), [Directory.GetCurrentDirectory(), "--format", "mp3", "--bit-depth", "24"]);
        exitCode.Should().NotBe(0);
    }

    // T040: --overwrite present → Overwrite=true
    [Fact]
    public async Task Invoke_WithOverwrite_SetsOverwriteTrue()
    {
        BatchConversionOptions? capturedOptions = null;
        var useCase = Substitute.For<IBatchConvertUseCase>();
        useCase.ExecuteAsync(Arg.Do<BatchConversionOptions>(o => capturedOptions = o), Arg.Any<CancellationToken>())
               .Returns(Task.FromResult<ErrorOr<Domain.Models.BatchSummary>>(new Domain.Models.BatchSummary(0, 0, 0, 0)));

        await InvokeAsync(BuildServiceProvider(useCase), [Directory.GetCurrentDirectory(), "--format", "mp3", "--overwrite"]);

        capturedOptions.Should().NotBeNull();
        capturedOptions!.Overwrite.Should().BeTrue();
    }

    // T045: --dry-run present → IsDryRun=true
    [Fact]
    public async Task Invoke_WithDryRun_SetsDryRunTrue()
    {
        BatchConversionOptions? capturedOptions = null;
        var useCase = Substitute.For<IBatchConvertUseCase>();
        useCase.ExecuteAsync(Arg.Do<BatchConversionOptions>(o => capturedOptions = o), Arg.Any<CancellationToken>())
               .Returns(Task.FromResult<ErrorOr<Domain.Models.BatchSummary>>(new Domain.Models.BatchSummary(0, 0, 0, 0)));

        await InvokeAsync(BuildServiceProvider(useCase), [Directory.GetCurrentDirectory(), "--format", "mp3", "--dry-run"]);

        capturedOptions.Should().NotBeNull();
        capturedOptions!.IsDryRun.Should().BeTrue();
        capturedOptions.Overwrite.Should().BeFalse();
    }

    // T045: --dry-run combined with --overwrite → both set correctly
    [Fact]
    public async Task Invoke_DryRunAndOverwrite_SetsBothFlags()
    {
        BatchConversionOptions? capturedOptions = null;
        var useCase = Substitute.For<IBatchConvertUseCase>();
        useCase.ExecuteAsync(Arg.Do<BatchConversionOptions>(o => capturedOptions = o), Arg.Any<CancellationToken>())
               .Returns(Task.FromResult<ErrorOr<Domain.Models.BatchSummary>>(new Domain.Models.BatchSummary(0, 0, 0, 0)));

        await InvokeAsync(BuildServiceProvider(useCase), [Directory.GetCurrentDirectory(), "--format", "mp3", "--dry-run", "--overwrite"]);

        capturedOptions.Should().NotBeNull();
        capturedOptions!.IsDryRun.Should().BeTrue();
        capturedOptions.Overwrite.Should().BeTrue();
    }
}
