using SpotifyClone.Shared.BuildingBlocks.Application.Pagination;

namespace SpotifyClone.Ingestion.Application.Features.ImportBatches.Queries;

public sealed record ImportBatchList(
    PagedList<ImportBatchSummary> Batches);
