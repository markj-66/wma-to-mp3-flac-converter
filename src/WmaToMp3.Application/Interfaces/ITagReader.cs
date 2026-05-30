using ErrorOr;
using WmaToMp3.Domain.Models;

namespace WmaToMp3.Application.Interfaces;

/// <summary>
/// Reads all supported metadata tags from the specified audio file.
/// Returns an AudioTag with null fields for any missing tags.
/// </summary>
public interface ITagReader
{
    ErrorOr<AudioTag> ReadTags(FilePath sourcePath);
}
