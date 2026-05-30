namespace WmaToMp3.Domain.Models;

public enum ConversionOutcome
{
    Converted,     // File was successfully converted
    Skipped,       // Output already existed and --overwrite was not set
    Failed,        // Conversion attempt failed
    WouldConvert,  // Dry-run: file would be converted
    WouldSkip      // Dry-run: file would be skipped (output already exists)
}
