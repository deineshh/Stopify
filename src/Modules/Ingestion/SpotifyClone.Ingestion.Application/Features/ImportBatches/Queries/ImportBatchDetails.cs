namespace SpotifyClone.Ingestion.Application.Features.ImportBatches.Queries;

public sealed record ImportBatchDetails(
    Guid Id,
    Guid RequestedBy,
    string Status,
    bool PublishAnywayRequested,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset? CompletedAtUtc,
    IReadOnlyList<ImportBatchAlbumSummary> Albums,
    IReadOnlyList<ImportBatchItemSummary> Items);
