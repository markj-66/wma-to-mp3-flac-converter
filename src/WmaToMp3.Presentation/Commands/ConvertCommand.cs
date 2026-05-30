using System.CommandLine;
using ErrorOr;
using Microsoft.Extensions.DependencyInjection;
using WmaToMp3.Application.UseCases;
using WmaToMp3.Domain.Models;

namespace WmaToMp3.Presentation.Commands;

public static class ConvertCommand
{
    public static RootCommand Build(IServiceProvider services)
    {
        var sourceFolder = new Argument<DirectoryInfo>(
            name: "source-folder",
            description: "Root folder to scan recursively for WMA files.");

        var formatOption = new Option<string>(
            name: "--format",
            description: "Output format: mp3 or flac.")
        {
            IsRequired = true
        };
        formatOption.AddValidator(r =>
        {
            var v = r.GetValueForOption(formatOption);
            if (!string.Equals(v, "mp3", StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(v, "flac", StringComparison.OrdinalIgnoreCase))
                r.ErrorMessage = $"--format must be 'mp3' or 'flac'. Got: '{v}'.";
        });

        var bitrateOption = new Option<int>(
            name: "--bitrate",
            description: "MP3 bitrate in kbps (128, 192, 256, 320). Default: 192.",
            getDefaultValue: () => 192);
        bitrateOption.AddValidator(r =>
        {
            var v = r.GetValueForOption(bitrateOption);
            int[] allowed = [128, 192, 256, 320];
            if (!allowed.Contains(v))
                r.ErrorMessage = $"--bitrate must be one of: {string.Join(", ", allowed)}. Got: {v}.";
        });

        var sampleRateOption = new Option<int?>(
            name: "--sample-rate",
            description: "FLAC sample rate in Hz (44100, 48000, 96000). Default: preserves source.");

        var bitDepthOption = new Option<int?>(
            name: "--bit-depth",
            description: "FLAC bit depth (16, 24). Default: preserves source.");

        var overwriteOption = new Option<bool>(
            name: "--overwrite",
            description: "Overwrite existing output files. Default: skip existing.");

        var dryRunOption = new Option<bool>(
            name: "--dry-run",
            description: "Preview what would be converted without modifying any files.");

        var root = new RootCommand("wma-to-mp3: Batch convert WMA audio files to MP3 or FLAC.")
        {
            sourceFolder,
            formatOption,
            bitrateOption,
            sampleRateOption,
            bitDepthOption,
            overwriteOption,
            dryRunOption
        };

        root.AddValidator(r =>
        {
            var format = r.GetValueForOption(formatOption) ?? string.Empty;
            if (string.Equals(format, "flac", StringComparison.OrdinalIgnoreCase))
            {
                // --bitrate is invalid with --format flac (V-005)
                var bitrate = r.GetValueForOption(bitrateOption);
                if (bitrate != 192) // user explicitly set it (default is 192, treat any explicit set as invalid)
                {
                    // We can't easily distinguish default from explicit in beta5 without parsing args ourselves
                    // so we check if --bitrate appears in the raw args
                    if (r.Children.Any(c => c.Symbol == bitrateOption && c.Tokens.Count > 0))
                        r.ErrorMessage = "--bitrate is only valid with --format mp3.";
                }
            }
            else if (string.Equals(format, "mp3", StringComparison.OrdinalIgnoreCase))
            {
                // --sample-rate and --bit-depth invalid with --format mp3 (V-007, V-009)
                if (r.GetValueForOption(sampleRateOption).HasValue)
                    r.ErrorMessage = "--sample-rate is only valid with --format flac.";
                else if (r.GetValueForOption(bitDepthOption).HasValue)
                    r.ErrorMessage = "--bit-depth is only valid with --format flac.";
            }
        });

        root.SetHandler(async (context) =>
        {
            var folder = context.ParseResult.GetValueForArgument(sourceFolder);
            var format = context.ParseResult.GetValueForOption(formatOption)!;
            var bitrate = context.ParseResult.GetValueForOption(bitrateOption);
            var sampleRate = context.ParseResult.GetValueForOption(sampleRateOption);
            var bitDepth = context.ParseResult.GetValueForOption(bitDepthOption);
            var overwrite = context.ParseResult.GetValueForOption(overwriteOption);
            var dryRun = context.ParseResult.GetValueForOption(dryRunOption);

            var rootFolderResult = FilePath.Create(folder.FullName);
            if (rootFolderResult.IsError)
            {
                Console.Error.WriteLine("Invalid source folder path.");
                context.ExitCode = 2;
                return;
            }

            Mp3Quality? mp3Quality = null;
            FlacQuality? flacQuality = null;

            if (string.Equals(format, "mp3", StringComparison.OrdinalIgnoreCase))
            {
                var qResult = Mp3Quality.Create(bitrate);
                if (qResult.IsError)
                {
                    Console.Error.WriteLine(qResult.FirstError.Description);
                    context.ExitCode = 2;
                    return;
                }
                mp3Quality = qResult.Value;
            }
            else
            {
                var qResult = FlacQuality.Create(sampleRate, bitDepth);
                if (qResult.IsError)
                {
                    Console.Error.WriteLine(qResult.FirstError.Description);
                    context.ExitCode = 2;
                    return;
                }
                flacQuality = qResult.Value;
            }

            var audioFormat = string.Equals(format, "mp3", StringComparison.OrdinalIgnoreCase)
                ? AudioFormat.Mp3
                : AudioFormat.Flac;

            var options = new BatchConversionOptions(
                RootFolder: rootFolderResult.Value,
                Format: audioFormat,
                Mp3Quality: mp3Quality,
                FlacQuality: flacQuality,
                Overwrite: overwrite,
                IsDryRun: dryRun);

            var useCase = services.GetRequiredService<IBatchConvertUseCase>();
            var result = await useCase.ExecuteAsync(options, context.GetCancellationToken());

            if (result.IsError)
            {
                Console.Error.WriteLine($"Fatal error: {result.FirstError.Description}");
                context.ExitCode = 2;
                return;
            }

            context.ExitCode = result.Value.ExitCode;
        });

        return root;
    }
}
