using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Queries;
using SpotifyClone.Shared.BuildingBlocks.Application.Pagination;

namespace SpotifyClone.Ingestion.Application.Features.ImportBatches.Queries.List;

public sealed record ListImportBatchesQuery(
    ImportBatchFilterParams Filters,
    PaginationParams Pagination)
    : IQuery<ImportBatchList>;
