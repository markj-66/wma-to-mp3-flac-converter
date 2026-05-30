using ErrorOr;

namespace WmaToMp3.Domain.Errors;

/// <summary>
/// Domain errors for the audio conversion process.
/// </summary>
public static class ConversionErrors
{
    public static class SourceFile
    {
        public static readonly Error NotFound = Error.NotFound(
            code: "Conversion.SourceFile.NotFound",
            description: "The WMA source file does not exist at the expected path.");

        public static readonly Error FormatUnsupported = Error.Validation(
            code: "Conversion.SourceFile.FormatUnsupported",
            description: "The file is not a valid WMA stream.");

        public static readonly Error ReadFailed = Error.Failure(
            code: "Conversion.SourceFile.ReadFailed",
            description: "An I/O error or corruption prevented reading the source file.");
    }

    public static class OutputFile
    {
        public static readonly Error AlreadyExists = Error.Conflict(
            code: "Conversion.OutputFile.AlreadyExists",
            description: "The output file already exists and --overwrite was not specified.");

        public static readonly Error WriteFailed = Error.Failure(
            code: "Conversion.OutputFile.WriteFailed",
            description: "An I/O error or permission issue prevented writing the output file.");
    }

    public static class Encoder
    {
        public static readonly Error Failed = Error.Failure(
            code: "Conversion.Encoder.Failed",
            description: "The FFmpeg process exited with a non-zero exit code.");
    }

    public static class Tags
    {
        public static readonly Error ReadFailed = Error.Unexpected(
            code: "Conversion.Tags.ReadFailed",
            description: "TagLib failed to read tags from the source file.");

        public static readonly Error WriteFailed = Error.Unexpected(
            code: "Conversion.Tags.WriteFailed",
            description: "TagLib failed to write tags to the output file.");
    }
}
