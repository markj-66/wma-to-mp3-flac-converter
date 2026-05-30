using ErrorOr;
using FFMpegCore;
using WmaToMp3.Application.Interfaces;
using WmaToMp3.Domain.Errors;

namespace WmaToMp3.Infrastructure.Audio;

public sealed class FfmpegEncoderAvailabilityChecker : IEncoderAvailabilityChecker
{
    private readonly string? _ffmpegPath;

    public FfmpegEncoderAvailabilityChecker(string? ffmpegPath = null)
    {
        _ffmpegPath = ffmpegPath;
    }

    public ErrorOr<Success> CheckEncoderAvailable()
    {
        try
        {
            if (_ffmpegPath is not null)
            {
                // Custom path provided — check file exists and is executable
                if (!File.Exists(_ffmpegPath))
                    return EncoderErrors.Encoder.NotFound;

                GlobalFFOptions.Configure(new FFOptions
                {
                    BinaryFolder = Path.GetDirectoryName(_ffmpegPath) ?? string.Empty
                });
                return Result.Success;
            }

            // No custom path — check PATH
            var pathOnSystem = FindFfmpegOnPath();
            if (pathOnSystem is null)
                return EncoderErrors.Encoder.NotFound;

            return Result.Success;
        }
        catch
        {
            return EncoderErrors.Encoder.NotFound;
        }
    }

    public static bool IsFfmpegOnPath() => FindFfmpegOnPath() is not null;

    private static string? FindFfmpegOnPath()
    {
        var pathEnv = Environment.GetEnvironmentVariable("PATH") ?? string.Empty;
        foreach (var dir in pathEnv.Split(Path.PathSeparator))
        {
            var candidate = Path.Combine(dir.Trim(), "ffmpeg.exe");
            if (File.Exists(candidate))
                return candidate;
        }
        return null;
    }
}
