using ErrorOr;
using FluentAssertions;
using WmaToMp3.Domain.Models;

namespace WmaToMp3.Domain.Tests.Models;

public class FilePathTests
{
    [Theory]
    [InlineData(@"C:\Music\song.wma")]
    [InlineData(@"relative/path/file.mp3")]
    [InlineData("file.flac")]
    public void Create_WithValidPath_ReturnsFilePath(string value)
    {
        var result = FilePath.Create(value);

        result.IsError.Should().BeFalse();
        result.Value.Value.Should().Be(value);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_WithNullOrWhitespace_ReturnsValidationError(string? value)
    {
        var result = FilePath.Create(value);

        result.IsError.Should().BeTrue();
        result.FirstError.Type.Should().Be(ErrorType.Validation);
    }

    [Fact]
    public void ToString_ReturnsUnderlyingValue()
    {
        var path = FilePath.Create(@"C:\test.wma").Value;

        path.ToString().Should().Be(@"C:\test.wma");
    }
}
