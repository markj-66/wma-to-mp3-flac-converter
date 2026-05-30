using WmaToMp3.Application.Interfaces;
using WmaToMp3.Domain.Models;

namespace WmaToMp3.Infrastructure.FileSystem;

public sealed class LocalFileExistenceChecker : IFileExistenceChecker
{
    public bool FileExists(FilePath path) => File.Exists(path.Value);
}
