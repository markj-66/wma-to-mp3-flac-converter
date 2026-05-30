using ErrorOr;
using FluentAssertions;
using WmaToMp3.Application.Errors;
using WmaToMp3.Domain.Models;
using WmaToMp3.Infrastructure.FileSystem;

namespace WmaToMp3.Infrastructure.Tests.FileSystem;

public class LocalAudioFileScannerTests : IDisposable
{
    private readonly string _tempDir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());

    public LocalAudioFileScannerTests() => Directory.CreateDirectory(_tempDir);

    public void Dispose()
    {
        if (Directory.Exists(_tempDir))
            Directory.Delete(_tempDir, recursive: true);
    }

    private static FilePath MakePath(string v) => FilePath.Create(v).Value;

    [Fact]
    public async Task ScanAsync_FolderWithWmaFiles_ReturnsCorrectAudioFileList()
    {
        File.WriteAllText(Path.Combine(_tempDir, "song1.wma"), "");
        File.WriteAllText(Path.Combine(_tempDir, "song2.WMA"), ""); // case-insensitive

        var result = await new LocalAudioFileScanner().ScanAsync(MakePath(_tempDir));

        result.IsError.Should().BeFalse();
        result.Value.Should().HaveCount(2);
        result.Value.Select(f => f.StemName).Should().BeEquivalentTo(["song1", "song2"]);
    }

    [Fact]
    public async Task ScanAsync_FolderNotFound_ReturnsScanError()
    {
        var result = await new LocalAudioFileScanner().ScanAsync(MakePath(@"C:\does-not-exist-xyz-12345"));

        result.IsError.Should().BeTrue();
        result.FirstError.Should().Be(ScanErrors.RootFolder.NotFound);
    }

    [Fact]
    public async Task ScanAsync_EmptyFolder_ReturnsEmptyList()
    {
        var result = await new LocalAudioFileScanner().ScanAsync(MakePath(_tempDir));

        result.IsError.Should().BeFalse();
        result.Value.Should().BeEmpty();
    }

    [Fact]
    public async Task ScanAsync_NonWmaFilesIgnored()
    {
        File.WriteAllText(Path.Combine(_tempDir, "song.mp3"), "");
        File.WriteAllText(Path.Combine(_tempDir, "song.flac"), "");
        File.WriteAllText(Path.Combine(_tempDir, "song.wma"), "");

        var result = await new LocalAudioFileScanner().ScanAsync(MakePath(_tempDir));

        result.IsError.Should().BeFalse();
        result.Value.Should().HaveCount(1);
    }

    [Fact]
    public async Task ScanAsync_NestedSubfolderFilesIncluded()
    {
        var subDir = Path.Combine(_tempDir, "Artist", "Album");
        Directory.CreateDirectory(subDir);
        File.WriteAllText(Path.Combine(_tempDir, "root.wma"), "");
        File.WriteAllText(Path.Combine(subDir, "nested.wma"), "");

        var result = await new LocalAudioFileScanner().ScanAsync(MakePath(_tempDir));

        result.IsError.Should().BeFalse();
        result.Value.Should().HaveCount(2);
    }

    [Fact]
    public async Task ScanAsync_AudioFile_HasCorrectProperties()
    {
        File.WriteAllText(Path.Combine(_tempDir, "My Song.wma"), "");

        var result = await new LocalAudioFileScanner().ScanAsync(MakePath(_tempDir));

        result.IsError.Should().BeFalse();
        var file = result.Value.Single();
        file.StemName.Should().Be("My Song");
        file.ParentDir.Value.Should().Be(_tempDir);
    }
}
