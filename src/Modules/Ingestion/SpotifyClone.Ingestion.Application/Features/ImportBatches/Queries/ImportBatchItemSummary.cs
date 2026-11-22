namespace SpotifyClone.Ingestion.Application.Features.ImportBatches.Queries;

public sealed record ImportBatchItemSummary(
    Guid Id,
    int Position,
    string Title,
    string AlbumKey,
    string Provider,
    string ExternalId,
    string Status,
    string? FailureReason,
    Guid? TrackId);
