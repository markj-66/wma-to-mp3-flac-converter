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

        // Run FFmpeg conversion
        try
        {
            bool success = request.Quality switch
            {
                Mp3AudioQuality mp3q => await FFMpegArguments
                    .FromFileInput(request.Source.SourcePath.Value)
                    .OutputToFile(outputPath.Value, overwrite: request.Overwrite, options => options
                        .WithAudioCodec(AudioCodec.LibMp3Lame)
                        .WithAudioBitrate(mp3q.Value.BitrateKbps))
                    .ProcessAsynchronously(),

                FlacAudioQuality flacQ => await ConvertToFlacAsync(request, flacQ, outputPath, ct),

                _ => throw new InvalidOperationException($"Unsupported quality type: {request.Quality.GetType().Name}")
            };

            if (!success)
            {
                TryDeleteOutput(outputPath.Value);
                return new ConversionResult(request.Source.SourcePath, null, ConversionOutcome.Failed, "FFmpeg process failed.");
            }
        }
        catch (Exception ex)
        {
            TryDeleteOutput(outputPath.Value);
            return new ConversionResult(request.Source.SourcePath, null, ConversionOutcome.Failed, ex.Message);
        }

        // Write tags to output
        var writeResult = _tagWriter.WriteTags(outputPath, tagsResult.Value);
        if (writeResult.IsError)
        {
            TryDeleteOutput(outputPath.Value);
            return new ConversionResult(request.Source.SourcePath, null, ConversionOutcome.Failed,
                writeResult.FirstError.Description);
        }

        return new ConversionResult(request.Source.SourcePath, outputPath, ConversionOutcome.Converted);
    }

    private static async Task<bool> ConvertToFlacAsync(ConversionRequest request, FlacAudioQuality flacQ, Domain.Models.FilePath outputPath, CancellationToken ct)
    {
        var args = FFMpegArguments
            .FromFileInput(request.Source.SourcePath.Value)
            .OutputToFile(outputPath.Value, overwrite: request.Overwrite, options =>
            {
                options.WithAudioCodec("flac");
                if (flacQ.Value.SampleRateHz.HasValue)
                    options.WithCustomArgument($"-ar {flacQ.Value.SampleRateHz.Value}");
                if (flacQ.Value.BitDepth.HasValue)
                    options.WithCustomArgument($"-sample_fmt s{flacQ.Value.BitDepth.Value}");
            });

        return await args.ProcessAsynchronously();
    }

    private static void TryDeleteOutput(string path)
    {
        try { if (File.Exists(path)) File.Delete(path); } catch { /* best effort */ }
    }
}
