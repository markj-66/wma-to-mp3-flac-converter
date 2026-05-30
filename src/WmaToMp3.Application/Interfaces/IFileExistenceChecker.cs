using WmaToMp3.Domain.Models;

namespace WmaToMp3.Application.Interfaces;

/// <summary>
/// Checks whether a file exists at the given path without performing any I/O on its contents.
/// Used by BatchConvertUseCase in dry-run mode to predict WouldConvert / WouldSkip outcomes
/// without violating the Application layer's prohibition on direct file system access.
/// </summary>
public interface IFileExistenceChecker
{
    bool FileExists(FilePath path);
}
