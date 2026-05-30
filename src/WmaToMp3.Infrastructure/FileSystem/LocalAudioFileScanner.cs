using ErrorOr;
using WmaToMp3.Application.Errors;
using WmaToMp3.Application.Interfaces;
using WmaToMp3.Domain.Models;

namespace WmaToMp3.Infrastructure.FileSystem;

public sealed class LocalAudioFileScanner : IAudioFileScanner
{
    public Task<ErrorOr<List<AudioFile>>> ScanAsync(FilePath rootPath, CancellationToken ct = default)
    {
        if (!Directory.Exists(rootPath.Value))
            return Task.FromResult<ErrorOr<List<AudioFile>>>(ScanErrors.RootFolder.NotFound);

        try
        {
            var files = Directory
                .EnumerateFiles(rootPath.Value, "*", SearchOption.AllDirectories)
                .Where(f => f.EndsWith(".wma", StringComparison.OrdinalIgnoreCase))
                .Select(f =>
                {
                    var stem = Path.GetFileNameWithoutExtension(f);
                    var parent = FilePath.Create(Path.GetDirectoryName(f)!).Value;
                    var source = FilePath.Create(f).Value;
                    return new AudioFile(source, stem, parent);
                })
                .ToList();

            return Task.FromResult<ErrorOr<List<AudioFile>>>(files);
        }
        catch (UnauthorizedAccessException)
        {
            return Task.FromResult<ErrorOr<List<AudioFile>>>(ScanErrors.RootFolder.AccessDenied);
        }
    }
}
