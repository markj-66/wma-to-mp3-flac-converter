namespace WmaToMp3.Domain.Models;

public record AudioTag(
    string? Title,
    string? Artist,
    string? AlbumArtist,
    string? Album,
    uint? TrackNumber,
    uint? TrackCount,
    uint? DiscNumber,
    uint? DiscCount,
    uint? Year,
    string? Genre,
    string? Comment,
    byte[]? AlbumArt,
    string? AlbumArtMimeType);
