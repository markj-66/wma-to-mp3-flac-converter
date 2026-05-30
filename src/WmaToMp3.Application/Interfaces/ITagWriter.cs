using ErrorOr;
using WmaToMp3.Domain.Models;

namespace WmaToMp3.Application.Interfaces;

/// <summary>
/// Writes the provided AudioTag to the output file at the given path.
/// </summary>
public interface ITagWriter
{
    ErrorOr<Success> WriteTags(FilePath outputPath, AudioTag tags);
}
