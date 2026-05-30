using ErrorOr;

namespace WmaToMp3.Application.Interfaces;

/// <summary>
/// Checks that the required audio encoding component is installed and accessible.
/// Must be called once at application startup before any file scanning or conversion.
/// </summary>
public interface IEncoderAvailabilityChecker
{
    ErrorOr<Success> CheckEncoderAvailable();
}
