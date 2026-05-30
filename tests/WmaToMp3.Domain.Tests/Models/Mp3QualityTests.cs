using ErrorOr;
using FluentAssertions;
using WmaToMp3.Domain.Models;

namespace WmaToMp3.Domain.Tests.Models;

public class Mp3QualityTests
{
    [Theory]
    [InlineData(128)]
    [InlineData(192)]
    [InlineData(256)]
    [InlineData(320)]
    public void Create_WithValidBitrate_ReturnsMp3Quality(int bitrate)
    {
        var result = Mp3Quality.Create(bitrate);

        result.IsError.Should().BeFalse();
        result.Value.BitrateKbps.Should().Be(bitrate);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(64)]
    [InlineData(160)]
    [InlineData(999)]
    public void Create_WithInvalidBitrate_ReturnsValidationError(int bitrate)
    {
        var result = Mp3Quality.Create(bitrate);

        result.IsError.Should().BeTrue();
        result.FirstError.Type.Should().Be(ErrorType.Validation);
    }

    [Fact]
    public void Default_HasBitrateOf192()
    {
        Mp3Quality.Default.BitrateKbps.Should().Be(192);
    }
}
