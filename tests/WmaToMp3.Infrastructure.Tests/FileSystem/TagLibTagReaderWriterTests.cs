using ErrorOr;
using FluentAssertions;
using WmaToMp3.Domain.Errors;
using WmaToMp3.Domain.Models;
using WmaToMp3.Infrastructure.FileSystem;

namespace WmaToMp3.Infrastructure.Tests.FileSystem;

public class TagLibTagReaderTests : IDisposable
{
    private readonly string _tempDir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());

    public TagLibTagReaderTests() => Directory.CreateDirectory(_tempDir);

    public void Dispose()
    {
        if (Directory.Exists(_tempDir))
            Directory.Delete(_tempDir, recursive: true);
    }

    private static FilePath MakePath(string v) => FilePath.Create(v).Value;

    [Fact]
    public void ReadTags_FileNotFound_ReturnsReadFailed()
    {
        var sut = new TagLibTagReader();
        var result = sut.ReadTags(MakePath(Path.Combine(_tempDir, "nonexistent.wma")));

        result.IsError.Should().BeTrue();
        result.FirstError.Should().Be(ConversionErrors.Tags.ReadFailed);
    }

    [Fact]
    public void ReadTags_CorruptFile_ReturnsReadFailed()
    {
        var path = Path.Combine(_tempDir, "corrupt.wma");
        File.WriteAllText(path, "not-a-valid-audio-file");

        var sut = new TagLibTagReader();
        var result = sut.ReadTags(MakePath(path));

        result.IsError.Should().BeTrue();
        result.FirstError.Should().Be(ConversionErrors.Tags.ReadFailed);
    }
}

public class TagLibTagWriterTests : IDisposable
{
    private readonly string _tempDir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());

    public TagLibTagWriterTests() => Directory.CreateDirectory(_tempDir);

    public void Dispose()
    {
        if (Directory.Exists(_tempDir))
            Directory.Delete(_tempDir, recursive: true);
    }

    private static FilePath MakePath(string v) => FilePath.Create(v).Value;

    [Fact]
    public void WriteTags_FileNotFound_ReturnsWriteFailed()
    {
        var sut = new TagLibTagWriter();
        var tags = new AudioTag(null, null, null, null, null, null, null, null, null, null, null, null, null);
        var result = sut.WriteTags(MakePath(Path.Combine(_tempDir, "nonexistent.mp3")), tags);

        result.IsError.Should().BeTrue();
        result.FirstError.Should().Be(ConversionErrors.Tags.WriteFailed);
    }
}
