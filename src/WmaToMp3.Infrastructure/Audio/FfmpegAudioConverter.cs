using ErrorOr;
using FFMpegCore;
using FFMpegCore.Enums;
using WmaToMp3.Application.Interfaces;
using WmaToMp3.Domain.Errors;
using WmaToMp3.Domain.Models;

namespace WmaToMp3.Infrastructure.Audio;

public sealed class FfmpegAudioConverter : IAudioConverter
{
    private readonly ITagReader _tagReader;
    private readonly ITagWriter _tagWriter;

    public FfmpegAudioConverter(ITagReader tagReader, ITagWriter tagWriter)
    {
        _tagReader = tagReader;
        _tagWriter = tagWriter;
    }

    public async Task<ErrorOr<ConversionResult>> ConvertAsync(ConversionRequest request, CancellationToken ct = default)
    {
        var outputPath = request.OutputPath;

        // Skip check (for non-overwrite non-dryrun)
        if (!request.Overwrite && File.Exists(outputPath.Value))
        {
            return new ConversionResult(request.Source.SourcePath, outputPath, ConversionOutcome.Skipped, "Output already exists.");
        }

        // Read tags before conversion
        var tagsResult = _tagReader.ReadTags(request.Source.SourcePath);
        if (tagsResult.IsError)
        {
            return new ConversionResult(request.Source.SourcePath, null, ConversionOutcome.Failed,
                tagsResult.FirstError.Description);
        }

        // Convert to a temp file in the local temp directory so that paths with spaces,
        // OneDrive-backed folders, or other write-restricted locations don't cause FFmpeg
        // to fail opening the output.  The temp file is moved to the final destination only
        // after both encoding and tag-writing succeed, keeping output atomic.
        var extension = Path.GetExtension(outputPath.Value);
        var tempFilePath = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid()}{extension}");

        try
        {
            bool success = request.Quality switch
            {
                Mp3AudioQuality mp3q => await FFMpegArguments
                    .FromFileInput(request.Source.SourcePath.Value)
                    .OutputToFile(tempFilePath, overwrite: true, options => options
                        .WithAudioCodec(AudioCodec.LibMp3Lame)
                        .WithAudioBitrate(mp3q.Value.BitrateKbps))
                    .ProcessAsynchronously(),

                FlacAudioQuality flacQ => await ConvertToFlacAsync(request.Source.SourcePath.Value, flacQ, tempFilePath, ct),

                _ => throw new InvalidOperationException($"Unsupported quality type: {request.Quality.GetType().Name}")
            };

            if (!success)
            {
                TryDeleteOutput(tempFilePath);
                return new ConversionResult(request.Source.SourcePath, null, ConversionOutcome.Failed, "FFmpeg process failed.");
            }
        }
        catch (Exception ex)
        {
            TryDeleteOutput(tempFilePath);
            return new ConversionResult(request.Source.SourcePath, null, ConversionOutcome.Failed, ex.Message);
        }

        // Write tags to temp file before moving to final destination
        var tempPathObj = FilePath.Create(tempFilePath).Value;
        var writeResult = _tagWriter.WriteTags(tempPathObj, tagsResult.Value);
        if (writeResult.IsError)
        {
            TryDeleteOutput(tempFilePath);
            return new ConversionResult(request.Source.SourcePath, null, ConversionOutcome.Failed,
                writeResult.FirstError.Description);
        }

        // Move temp file to final destination
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(outputPath.Value)!);
            File.Move(tempFilePath, outputPath.Value, overwrite: true);
        }
        catch (Exception ex)
        {
            TryDeleteOutput(tempFilePath);
            return new ConversionResult(request.Source.SourcePath, null, ConversionOutcome.Failed,
                $"Failed to move output to destination: {ex.Message}");
        }

        return new ConversionResult(request.Source.SourcePath, outputPath, ConversionOutcome.Converted);
    }

    private static async Task<bool> ConvertToFlacAsync(string inputPath, FlacAudioQuality flacQ, string outputPath, CancellationToken ct)
    {
        var args = FFMpegArguments
            .FromFileInput(inputPath)
            .OutputToFile(outputPath, overwrite: true, options =>
            {
                options.WithAudioCodec("flac");
                if (flacQ.Value.SampleRateHz.HasValue)
                    options.WithCustomArgument($"-ar {flacQ.Value.SampleRateHz.Value}");
                if (flacQ.Value.BitDepth.HasValue)
                {
                    // FFmpeg FLAC encoder has no s24 format; 24-bit uses s32 + bits_per_raw_sample
                    var sampleFmt = flacQ.Value.BitDepth.Value == 16 ? "s16" : "s32";
                    options.WithCustomArgument($"-sample_fmt {sampleFmt}");
                    if (flacQ.Value.BitDepth.Value == 24)
                        options.WithCustomArgument("-bits_per_raw_sample 24");
                }
            });

        return await args.ProcessAsynchronously();
    }

    private static void TryDeleteOutput(string path)
    {
        try { if (File.Exists(path)) File.Delete(path); } catch { /* best effort */ }
    }
}
