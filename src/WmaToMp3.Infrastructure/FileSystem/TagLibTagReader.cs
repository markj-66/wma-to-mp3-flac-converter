using ErrorOr;
using TagLib;
using WmaToMp3.Application.Interfaces;
using WmaToMp3.Domain.Errors;
using WmaToMp3.Domain.Models;

namespace WmaToMp3.Infrastructure.FileSystem;

public sealed class TagLibTagReader : ITagReader
{
    public ErrorOr<AudioTag> ReadTags(Domain.Models.FilePath sourcePath)
    {
        try
        {
            using var file = TagLib.File.Create(sourcePath.Value);
            var tag = file.Tag;

            byte[]? albumArt = null;
            string? albumArtMime = null;
            var picture = tag.Pictures.FirstOrDefault();
            if (picture is not null)
            {
                albumArt = picture.Data.Data;
                albumArtMime = picture.MimeType;
            }

            return new AudioTag(
                Title: tag.Title,
                Artist: tag.FirstPerformer,
                AlbumArtist: tag.FirstAlbumArtist,
                Album: tag.Album,
                TrackNumber: tag.Track == 0 ? null : tag.Track,
                TrackCount: tag.TrackCount == 0 ? null : tag.TrackCount,
                DiscNumber: tag.Disc == 0 ? null : tag.Disc,
                DiscCount: tag.DiscCount == 0 ? null : tag.DiscCount,
                Year: tag.Year == 0 ? null : tag.Year,
                Genre: tag.FirstGenre,
                Comment: tag.Comment,
                AlbumArt: albumArt,
                AlbumArtMimeType: albumArtMime);
        }
        catch (CorruptFileException)
        {
            return ConversionErrors.Tags.ReadFailed;
        }
        catch (UnsupportedFormatException)
        {
            return ConversionErrors.Tags.ReadFailed;
        }
        catch
        {
            return ConversionErrors.Tags.ReadFailed;
        }
    }
}
