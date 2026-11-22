using SpotifyClone.Ingestion.Application.Features.ImportBatches.Queries;
using SpotifyClone.Ingestion.Domain.Aggregates.ImportBatches.ValueObjects;
using SpotifyClone.Shared.BuildingBlocks.Application.Pagination;

namespace SpotifyClone.Ingestion.Application.Abstractions.Data;

public interface IImportBatchReadService
{
    Task<ImportBatchDetails?> GetDetailsAsync(
        ImportBatchId id,
        CancellationToken cancellationToken = default);

    Task<PagedList<ImportBatchSummary>> ListAsync(
        ImportBatchFilterParams filters,
        PaginationParams pagination,
        CancellationToken cancellationToken = default);

    /// <summary>Earlier successful imports of the same source videos, for the duplicate warning.</summary>
    Task<IReadOnlyList<PreviousImport>> FindPreviousImportsAsync(
        string provider,
        IReadOnlyCollection<string> externalIds,
        CancellationToken cancellationToken = default);
}
