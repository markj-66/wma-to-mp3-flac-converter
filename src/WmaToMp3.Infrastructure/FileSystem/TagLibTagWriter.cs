using ErrorOr;
using TagLib;
using WmaToMp3.Application.Interfaces;
using WmaToMp3.Domain.Errors;
using WmaToMp3.Domain.Models;

namespace WmaToMp3.Infrastructure.FileSystem;

public sealed class TagLibTagWriter : ITagWriter
{
    public ErrorOr<Success> WriteTags(Domain.Models.FilePath outputPath, AudioTag tags)
    {
        try
        {
            using var file = TagLib.File.Create(outputPath.Value);
            var tag = file.Tag;

            if (tags.Title is not null) tag.Title = tags.Title;
            if (tags.Artist is not null) tag.Performers = [tags.Artist];
            if (tags.AlbumArtist is not null) tag.AlbumArtists = [tags.AlbumArtist];
            if (tags.Album is not null) tag.Album = tags.Album;
            if (tags.TrackNumber.HasValue) tag.Track = tags.TrackNumber.Value;
            if (tags.TrackCount.HasValue) tag.TrackCount = tags.TrackCount.Value;
            if (tags.DiscNumber.HasValue) tag.Disc = tags.DiscNumber.Value;
            if (tags.DiscCount.HasValue) tag.DiscCount = tags.DiscCount.Value;
            if (tags.Year.HasValue) tag.Year = tags.Year.Value;
            if (tags.Genre is not null) tag.Genres = [tags.Genre];
            if (tags.Comment is not null) tag.Comment = tags.Comment;
            if (tags.AlbumArt is not null)
            {
                tag.Pictures = [new Picture(new ByteVector(tags.AlbumArt))
                {
                    MimeType = tags.AlbumArtMimeType ?? "image/jpeg",
                    Type = PictureType.FrontCover
                }];
            }

            file.Save();
            return Result.Success;
        }
        catch
        {
            return ConversionErrors.Tags.WriteFailed;
        }
    }
}
