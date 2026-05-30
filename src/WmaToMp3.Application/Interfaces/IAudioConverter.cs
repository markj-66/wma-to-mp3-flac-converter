using ErrorOr;
using WmaToMp3.Domain.Models;

namespace WmaToMp3.Application.Interfaces;

/// <summary>
/// Converts a single audio file per the supplied ConversionRequest.
/// In dry-run mode, performs all validation but makes no file system changes.
/// </summary>
public interface IAudioConverter
{
    Task<ErrorOr<ConversionResult>> ConvertAsync(ConversionRequest request, CancellationToken ct = default);
}
