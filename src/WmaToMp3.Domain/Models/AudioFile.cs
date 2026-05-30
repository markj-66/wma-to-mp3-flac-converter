namespace WmaToMp3.Domain.Models;

public record AudioFile(FilePath SourcePath, string StemName, FilePath ParentDir)
{
    public FilePath OutputPath(AudioFormat format)
    {
        var extension = format switch
        {
            AudioFormat.Mp3 => ".mp3",
            AudioFormat.Flac => ".flac",
            _ => throw new ArgumentOutOfRangeException(nameof(format), format, null)
        };

        var outputValue = Path.Combine(ParentDir.Value, StemName + extension);
        // FilePath.Create always succeeds for a non-empty constructed path
        return FilePath.Create(outputValue).Value;
    }
}
