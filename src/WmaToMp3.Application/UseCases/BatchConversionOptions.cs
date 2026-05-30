using WmaToMp3.Domain.Models;

namespace WmaToMp3.Application.UseCases;

public record BatchConversionOptions(
    Domain.Models.FilePath RootFolder,
    Domain.Models.AudioFormat Format,
    Domain.Models.Mp3Quality? Mp3Quality,
    Domain.Models.FlacQuality? FlacQuality,
    bool Overwrite,
    bool IsDryRun);
