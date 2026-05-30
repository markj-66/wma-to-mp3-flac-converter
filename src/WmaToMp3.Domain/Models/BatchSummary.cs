namespace WmaToMp3.Domain.Models;

public record BatchSummary(
    int TotalFound,
    int Converted,
    int Skipped,
    int Failed,
    bool IsDryRun = false)
{
    /// <summary>
    /// Exit code: 0 if no failures, 1 if at least one file failed.
    /// Exit code 2 (startup/arg errors) is never stored in BatchSummary.
    /// </summary>
    public int ExitCode => Failed == 0 ? 0 : 1;
}
