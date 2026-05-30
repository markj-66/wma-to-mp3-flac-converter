using ErrorOr;
using FluentAssertions;
using WmaToMp3.Domain.Models;

namespace WmaToMp3.Domain.Tests.Models;

public class FlacQualityTests
{
    [Fact]
    public void Create_WithNullNullPreservesSource()
    {
        var result = FlacQuality.Create(null, null);

        result.IsError.Should().BeFalse();
        result.Value.SampleRateHz.Should().BeNull();
        result.Value.BitDepth.Should().BeNull();
    }

    [Theory]
    [InlineData(44100)]
    [InlineData(48000)]
    [InlineData(96000)]
    public void Create_WithValidSampleRate_Succeeds(int sampleRate)
    {
        var result = FlacQuality.Create(sampleRate, null);

        result.IsError.Should().BeFalse();
        result.Value.SampleRateHz.Should().Be(sampleRate);
    }

    [Theory]
    [InlineData(16)]
    [InlineData(24)]
    public void Create_WithValidBitDepth_Succeeds(int bitDepth)
    {
        var result = FlacQuality.Create(null, bitDepth);

        result.IsError.Should().BeFalse();
        result.Value.BitDepth.Should().Be(bitDepth);
    }

    [Theory]
    [InlineData(22050)]
    [InlineData(8000)]
    [InlineData(192000)]
    public void Create_WithInvalidSampleRate_ReturnsValidationError(int sampleRate)
    {
        var result = FlacQuality.Create(sampleRate, null);

        result.IsError.Should().BeTrue();
        result.FirstError.Type.Should().Be(ErrorType.Validation);
    }

    [Theory]
    [InlineData(8)]
    [InlineData(32)]
    public void Create_WithInvalidBitDepth_ReturnsValidationError(int bitDepth)
    {
        var result = FlacQuality.Create(null, bitDepth);

        result.IsError.Should().BeTrue();
        result.FirstError.Type.Should().Be(ErrorType.Validation);
    }

    [Fact]
    public void PreserveSource_HasNullBothFields()
    {
        var q = FlacQuality.PreserveSource;

        q.SampleRateHz.Should().BeNull();
        q.BitDepth.Should().BeNull();
    }

    [Fact]
    public void Create_WithBothValues_Succeeds()
    {
        var result = FlacQuality.Create(48000, 24);

        result.IsError.Should().BeFalse();
        result.Value.SampleRateHz.Should().Be(48000);
        result.Value.BitDepth.Should().Be(24);
    }
}
