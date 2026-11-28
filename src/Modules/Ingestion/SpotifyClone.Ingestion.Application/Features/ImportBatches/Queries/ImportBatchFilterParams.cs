namespace SpotifyClone.Ingestion.Application.Features.ImportBatches.Queries;

public sealed record ImportBatchFilterParams(
    Guid? RequestedBy = null,
    string? Status = null);
