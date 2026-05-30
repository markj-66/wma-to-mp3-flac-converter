using WmaToMp3.Application.Interfaces;
using WmaToMp3.Domain.Models;

namespace WmaToMp3.Presentation.Output;

public sealed class ConsoleProgressReporter : IProgressReporter
{
    private readonly Lock _lock = new();

    public void Report(ConversionResult result)
    {
        var line = result.Outcome switch
        {
            ConversionOutcome.Converted => $"  ✓ Converted: {result.OutputPath?.Value}",
            ConversionOutcome.Skipped => $"  ⊘ Skipped:   {result.SourcePath.Value} — {result.Reason ?? "output exists"}",
            ConversionOutcome.Failed => $"  ✗ Failed:    {result.SourcePath.Value} — {result.Reason ?? "unknown error"}",
            ConversionOutcome.WouldConvert => $"  ~ Would convert: {result.SourcePath.Value}",
            ConversionOutcome.WouldSkip => $"  ~ Would skip:    {result.SourcePath.Value} — output exists",
            _ => $"  ? Unknown:   {result.SourcePath.Value}"
        };

        lock (_lock)
        {
            Console.WriteLine(line);
        }
    }

    public void ReportSummary(BatchSummary summary)
    {
        lock (_lock)
        {
            Console.WriteLine();
            if (summary.IsDryRun)
            {
                Console.WriteLine("─────────────────────────────────────────────────────");
                Console.WriteLine("  Dry-run complete (no files were modified)");
                Console.WriteLine($"  Files found:          {summary.TotalFound}");
                Console.WriteLine($"  Would convert:        {summary.Converted}");
                Console.WriteLine($"  Would skip:           {summary.Skipped}");
                Console.WriteLine("─────────────────────────────────────────────────────");
            }
            else
            {
                Console.WriteLine("─────────────────────────────────────────────────────");
                Console.WriteLine("  Conversion complete");
                Console.WriteLine($"  Files found:          {summary.TotalFound}");
                Console.WriteLine($"  Successfully converted: {summary.Converted}");
                Console.WriteLine($"  Skipped (existing):   {summary.Skipped}");
                Console.WriteLine($"  Failed:               {summary.Failed}");
                Console.WriteLine("─────────────────────────────────────────────────────");
            }
        }
    }
}
