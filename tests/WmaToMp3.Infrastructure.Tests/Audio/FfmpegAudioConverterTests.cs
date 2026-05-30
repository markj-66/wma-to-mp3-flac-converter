using ErrorOr;
using FluentAssertions;
using NSubstitute;
using WmaToMp3.Application.Interfaces;
using WmaToMp3.Domain.Errors;
using WmaToMp3.Domain.Models;
using WmaToMp3.Infrastructure.Audio;

namespace WmaToMp3.Infrastructure.Tests.Audio;

public class FfmpegAudioConverterTests
{
    private readonly ITagReader _tagReader = Substitute.For<ITagReader>();
    private readonly ITagWriter _tagWriter = Substitute.For<ITagWriter>();

    private static FilePath MakePath(string v) => FilePath.Create(v).Value;

    private FfmpegAudioConverter CreateSut() => new(_tagReader, _tagWriter);

    private static AudioTag EmptyTag => new(null, null, null, null, null, null, null, null, null, null, null, null, null);

    [Fact]
    public async Task ConvertAsync_OutputExistsAndNoOverwrite_ReturnsSkipped()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        Directory.CreateDirectory(tempDir);
        try
        {
            var sourcePath = MakePath(Path.Combine(tempDir, "song.wma"));
            var outputPath = MakePath(Path.Combine(tempDir, "song.mp3"));
            File.WriteAllText(outputPath.Value, ""); // output already exists

            var audioFile = new AudioFile(sourcePath, "song", MakePath(tempDir));
            var request = new ConversionRequest(audioFile, AudioFormat.Mp3, new Mp3AudioQuality(Mp3Quality.Default), outputPath, Overwrite: false, IsDryRun: false);

            var result = await CreateSut().ConvertAsync(request);

            result.IsError.Should().BeFalse();
            result.Value.Outcome.Should().Be(ConversionOutcome.Skipped);
        }
        finally
        {
            Directory.Delete(tempDir, recursive: true);
        }
    }

    [Fact]
    public async Task ConvertAsync_TagReadFails_ReturnsFailedResult()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        Directory.CreateDirectory(tempDir);
        try
        {
            var sourcePath = MakePath(Path.Combine(tempDir, "song.wma"));
            File.WriteAllText(sourcePath.Value, "");
            var outputPath = MakePath(Path.Combine(tempDir, "song.mp3"));

            _tagReader.ReadTags(Arg.Any<FilePath>()).Returns(ConversionErrors.Tags.ReadFailed);

            var audioFile = new AudioFile(sourcePath, "song", MakePath(tempDir));
            var request = new ConversionRequest(audioFile, AudioFormat.Mp3, new Mp3AudioQuality(Mp3Quality.Default), outputPath, Overwrite: false, IsDryRun: false);

            var result = await CreateSut().ConvertAsync(request);

            result.IsError.Should().BeFalse();
            result.Value.Outcome.Should().Be(ConversionOutcome.Failed);
        }
        finally
        {
            Directory.Delete(tempDir, recursive: true);
        }
    }

    // T035: FLAC path — output exists, no overwrite → Skipped (reuses same skip logic)
    [Fact]
    public async Task ConvertAsync_FlacOutputExistsAndNoOverwrite_ReturnsSkipped()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        Directory.CreateDirectory(tempDir);
        try
        {
            var sourcePath = MakePath(Path.Combine(tempDir, "song.wma"));
            var outputPath = MakePath(Path.Combine(tempDir, "song.flac"));
            File.WriteAllText(outputPath.Value, ""); // output already exists

            var audioFile = new AudioFile(sourcePath, "song", MakePath(tempDir));
            var flacQuality = FlacQuality.Create(null, null).Value;
            var request = new ConversionRequest(audioFile, AudioFormat.Flac, new FlacAudioQuality(flacQuality), outputPath, Overwrite: false, IsDryRun: false);

            var result = await CreateSut().ConvertAsync(request);

            result.IsError.Should().BeFalse();
            result.Value.Outcome.Should().Be(ConversionOutcome.Skipped);
        }
        finally
        {
            Directory.Delete(tempDir, recursive: true);
        }
    }

    // T035: FLAC path — tag read fails → Failed result
    [Fact]
    public async Task ConvertAsync_FlacTagReadFails_ReturnsFailedResult()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        Directory.CreateDirectory(tempDir);
        try
        {
            var sourcePath = MakePath(Path.Combine(tempDir, "song.wma"));
            File.WriteAllText(sourcePath.Value, "");
            var outputPath = MakePath(Path.Combine(tempDir, "song.flac"));

            _tagReader.ReadTags(Arg.Any<FilePath>()).Returns(ConversionErrors.Tags.ReadFailed);

            var audioFile = new AudioFile(sourcePath, "song", MakePath(tempDir));
            var flacQuality = FlacQuality.Create(null, null).Value;
            var request = new ConversionRequest(audioFile, AudioFormat.Flac, new FlacAudioQuality(flacQuality), outputPath, Overwrite: false, IsDryRun: false);

            var result = await CreateSut().ConvertAsync(request);

            result.IsError.Should().BeFalse();
            result.Value.Outcome.Should().Be(ConversionOutcome.Failed);
        }
        finally
        {
            Directory.Delete(tempDir, recursive: true);
        }
    }

    // T039: Overwrite=true + output exists → conversion should proceed (tag read, not Skipped)
    [Fact]
    public async Task ConvertAsync_OutputExistsAndOverwriteTrue_ProceedsToTagRead()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        Directory.CreateDirectory(tempDir);
        try
        {
            var sourcePath = MakePath(Path.Combine(tempDir, "song.wma"));
            var outputPath = MakePath(Path.Combine(tempDir, "song.mp3"));
            File.WriteAllText(outputPath.Value, ""); // output already exists

            // Return tag read failure to confirm we got past the skip check
            _tagReader.ReadTags(Arg.Any<FilePath>()).Returns(ConversionErrors.Tags.ReadFailed);

            var audioFile = new AudioFile(sourcePath, "song", MakePath(tempDir));
            var request = new ConversionRequest(audioFile, AudioFormat.Mp3, new Mp3AudioQuality(Mp3Quality.Default), outputPath, Overwrite: true, IsDryRun: false);

            var result = await CreateSut().ConvertAsync(request);

            // Confirms we didn't skip — we proceeded to tag read which failed
            result.IsError.Should().BeFalse();
            result.Value.Outcome.Should().Be(ConversionOutcome.Failed);
            result.Value.Reason.Should().NotBeNullOrEmpty();
        }
        finally
        {
            Directory.Delete(tempDir, recursive: true);
        }
    }
}
