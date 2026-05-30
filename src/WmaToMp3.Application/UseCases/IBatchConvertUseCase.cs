using ErrorOr;
using WmaToMp3.Application.Interfaces;
using WmaToMp3.Application.UseCases;
using WmaToMp3.Domain.Models;

namespace WmaToMp3.Application.UseCases;

/// <summary>Abstraction over BatchConvertUseCase for easier testing of Presentation layer.</summary>
public interface IBatchConvertUseCase
{
    Task<ErrorOr<BatchSummary>> ExecuteAsync(BatchConversionOptions options, CancellationToken ct = default);
}
