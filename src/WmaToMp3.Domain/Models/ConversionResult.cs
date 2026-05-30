namespace WmaToMp3.Domain.Models;

public record ConversionResult(
    FilePath SourcePath,
    FilePath? OutputPath,
    ConversionOutcome Outcome,
    string? Reason = null);
