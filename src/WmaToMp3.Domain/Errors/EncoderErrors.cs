using ErrorOr;

namespace WmaToMp3.Domain.Errors;

/// <summary>
/// Domain errors related to the audio encoder (FFmpeg) availability.
/// </summary>

public static class EncoderErrors
{
    public static class Encoder
    {
        public static readonly Error NotFound = Error.Failure(
            code: "Encoder.NotFound",
            description: "The FFmpeg binary was not found on the host. Please install FFmpeg and ensure it is available on the PATH.");
    }
}
