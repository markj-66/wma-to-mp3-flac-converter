using WmaToMp3.Domain.Models;

namespace WmaToMp3.Application.Interfaces;

/// <summary>
/// Reports the outcome of a single file operation to the output channel (console).
/// Called from the Application layer after each file completes.
/// </summary>
public interface IProgressReporter
{
    void Report(ConversionResult result);
    void ReportSummary(BatchSummary summary);
}
