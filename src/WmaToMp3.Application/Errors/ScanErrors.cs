using ErrorOr;

namespace WmaToMp3.Application.Errors;

/// <summary>
/// Application errors for the file-system scanning process.
/// </summary>
public static class ScanErrors
{
    public static class RootFolder
    {
        public static readonly Error NotFound = Error.NotFound(
            code: "Scan.RootFolder.NotFound",
            description: "The specified source folder does not exist.");

        public static readonly Error AccessDenied = Error.Failure(
            code: "Scan.RootFolder.AccessDenied",
            description: "Insufficient permissions to read the specified source folder.");
    }
}
