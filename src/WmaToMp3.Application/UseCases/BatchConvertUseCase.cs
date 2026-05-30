using ErrorOr;
using WmaToMp3.Application.Interfaces;
using WmaToMp3.Domain.Models;

namespace WmaToMp3.Application.UseCases;

public sealed class BatchConvertUseCase : IBatchConvertUseCase
{
    private readonly IEncoderAvailabilityChecker _encoderChecker;
    private readonly IAudioFileScanner _scanner;
    private readonly IAudioConverter _converter;
    private readonly IProgressReporter _reporter;
    private readonly IFileExistenceChecker _existenceChecker;

    public BatchConvertUseCase(
        IEncoderAvailabilityChecker encoderChecker,
        IAudioFileScanner scanner,
        IAudioConverter converter,
        IProgressReporter reporter,
        IFileExistenceChecker existenceChecker)
    {
        _encoderChecker = encoderChecker;
        _scanner = scanner;
        _converter = converter;
        _reporter = reporter;
        _existenceChecker = existenceChecker;
    }

    public async Task<ErrorOr<BatchSummary>> ExecuteAsync(BatchConversionOptions options, CancellationToken ct = default)
    {
        var encoderCheck = _encoderChecker.CheckEncoderAvailable();
        if (encoderCheck.IsError)
            return encoderCheck.FirstError;

        var scanResult = await _scanner.ScanAsync(options.RootFolder, ct);
        if (scanResult.IsError)
            return scanResult.FirstError;

        var files = scanResult.Value;
        if (files.Count == 0)
            return new BatchSummary(0, 0, 0, 0, options.IsDryRun);

        var converted = 0;
        var skipped = 0;
        var failed = 0;
        var lockObj = new object();

        await Parallel.ForEachAsync(files,
            new ParallelOptions { MaxDegreeOfParallelism = Environment.ProcessorCount, CancellationToken = ct },
            async (audioFile, fileCt) =>
            {
                var outputPath = audioFile.OutputPath(options.Format);

                ConversionResult result;

                if (options.IsDryRun)
                {
                    var exists = _existenceChecker.FileExists(outputPath);
                    var outcome = (exists && !options.Overwrite) ? ConversionOutcome.WouldSkip : ConversionOutcome.WouldConvert;
                    result = new ConversionResult(audioFile.SourcePath, outputPath, outcome);
                }
                else
                {
                    var quality = BuildQuality(options);
                    var request = new ConversionRequest(audioFile, options.Format, quality, outputPath, options.Overwrite, options.IsDryRun);
                    var convResult = await _converter.ConvertAsync(request, fileCt);

                    result = convResult.IsError
                        ? new ConversionResult(audioFile.SourcePath, null, ConversionOutcome.Failed, convResult.FirstError.Description)
                        : convResult.Value;
                }

                _reporter.Report(result);

                lock (lockObj)
                {
                    switch (result.Outcome)
                    {
                        case ConversionOutcome.Converted:
                        case ConversionOutcome.WouldConvert:
                            converted++;
                            break;
                        case ConversionOutcome.Skipped:
                        case ConversionOutcome.WouldSkip:
                            skipped++;
                            break;
                        case ConversionOutcome.Failed:
                            failed++;
                            break;
                    }
                }
            });

        var summary = new BatchSummary(files.Count, converted, skipped, failed, options.IsDryRun);
        _reporter.ReportSummary(summary);
        return summary;
    }

    private static AudioQuality BuildQuality(BatchConversionOptions options) =>
        options.Format switch
        {
            AudioFormat.Mp3 => new Mp3AudioQuality(options.Mp3Quality ?? Mp3Quality.Default),
            AudioFormat.Flac => new FlacAudioQuality(options.FlacQuality ?? FlacQuality.PreserveSource),
            _ => throw new ArgumentOutOfRangeException(nameof(options.Format))
        };
}
