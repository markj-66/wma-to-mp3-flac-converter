namespace WmaToMp3.Domain.Models;

public record ConversionRequest(
    AudioFile Source,
    AudioFormat Format,
    AudioQuality Quality,
    FilePath OutputPath,
    bool Overwrite,
    bool IsDryRun);
