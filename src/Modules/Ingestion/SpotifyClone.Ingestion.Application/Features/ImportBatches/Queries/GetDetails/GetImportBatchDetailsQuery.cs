using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Queries;

namespace SpotifyClone.Ingestion.Application.Features.ImportBatches.Queries.GetDetails;

public sealed record GetImportBatchDetailsQuery(
    Guid BatchId)
    : IQuery<ImportBatchDetails>;
