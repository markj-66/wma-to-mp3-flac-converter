using ErrorOr;
using WmaToMp3.Domain.Models;

namespace WmaToMp3.Application.Interfaces;

/// <summary>
/// Recursively scans the given root directory for WMA files.
/// </summary>
public interface IAudioFileScanner
{
    Task<ErrorOr<List<AudioFile>>> ScanAsync(FilePath rootPath, CancellationToken ct = default);
}
