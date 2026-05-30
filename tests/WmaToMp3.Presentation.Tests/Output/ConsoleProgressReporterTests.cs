using FluentAssertions;
using WmaToMp3.Domain.Models;
using WmaToMp3.Presentation.Output;

namespace WmaToMp3.Presentation.Tests.Output;

public class ConsoleProgressReporterTests
{
    private static FilePath MakePath(string v) => FilePath.Create(v).Value;

    private static string CaptureConsoleOutput(Action action)
    {
        var original = Console.Out;
        using var sw = new StringWriter();
        Console.SetOut(sw);
        try
        {
            action();
        }
        finally
        {
            Console.SetOut(original);
        }
        return sw.ToString();
    }

    // T044: WouldConvert → outputs "~ Would convert" line
    [Fact]
    public void Report_WouldConvert_OutputsWouldConvertLine()
    {
        var sut = new ConsoleProgressReporter();
        var result = new ConversionResult(MakePath(@"C:\Music\song.wma"), null, ConversionOutcome.WouldConvert);

        var output = CaptureConsoleOutput(() => sut.Report(result));

        output.Should().Contain("Would convert");
        output.Should().Contain("song.wma");
    }

    // T044: WouldSkip → outputs "~ Would skip" line
    [Fact]
    public void Report_WouldSkip_OutputsWouldSkipLine()
    {
        var sut = new ConsoleProgressReporter();
        var result = new ConversionResult(MakePath(@"C:\Music\song.wma"), null, ConversionOutcome.WouldSkip);

        var output = CaptureConsoleOutput(() => sut.Report(result));

        output.Should().Contain("Would skip");
        output.Should().Contain("song.wma");
    }

    // T044: dry-run summary banner includes "no files were modified"
    [Fact]
    public void ReportSummary_DryRun_IncludesNoFilesModifiedText()
    {
        var sut = new ConsoleProgressReporter();
        var summary = new BatchSummary(5, 3, 2, 0, IsDryRun: true);

        var output = CaptureConsoleOutput(() => sut.ReportSummary(summary));

        output.Should().Contain("no files were modified");
        output.Should().Contain("Dry-run complete");
    }

    // T044: normal summary (non-dry-run)
    [Fact]
    public void ReportSummary_Normal_IncludesConversionCompleteText()
    {
        var sut = new ConsoleProgressReporter();
        var summary = new BatchSummary(3, 2, 1, 0, IsDryRun: false);

        var output = CaptureConsoleOutput(() => sut.ReportSummary(summary));

        output.Should().Contain("Conversion complete");
        output.Should().NotContain("no files were modified");
    }
}
