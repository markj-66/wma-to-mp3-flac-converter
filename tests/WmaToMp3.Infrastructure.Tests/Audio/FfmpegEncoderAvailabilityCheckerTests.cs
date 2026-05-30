using ErrorOr;
using FluentAssertions;
using WmaToMp3.Domain.Errors;
using WmaToMp3.Infrastructure.Audio;

namespace WmaToMp3.Infrastructure.Tests.Audio;

public class FfmpegEncoderAvailabilityCheckerTests
{
    [Fact]
    public void CheckEncoderAvailable_WhenFfmpegFound_ReturnsSuccess()
    {
        // This test requires FFmpeg on PATH; it's an integration-style test.
        // We skip it in CI when FFmpeg is not present using an environment check.
        if (!FfmpegEncoderAvailabilityChecker.IsFfmpegOnPath())
        {
            return; // Skip gracefully — encoder absent on test host
        }

        var sut = new FfmpegEncoderAvailabilityChecker();
        var result = sut.CheckEncoderAvailable();

        result.IsError.Should().BeFalse();
    }

    [Fact]
    public void CheckEncoderAvailable_WhenFfmpegMissing_ReturnsEncoderNotFound()
    {
        // Force FFmpeg to a non-existent path to simulate missing encoder
        var sut = new FfmpegEncoderAvailabilityChecker(@"C:\does-not-exist\ffmpeg.exe");
        var result = sut.CheckEncoderAvailable();

        result.IsError.Should().BeTrue();
        result.FirstError.Should().Be(EncoderErrors.Encoder.NotFound);
    }
}
