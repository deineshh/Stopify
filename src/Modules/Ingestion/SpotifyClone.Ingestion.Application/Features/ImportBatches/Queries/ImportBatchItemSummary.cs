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
    string? FailureStage,
    IReadOnlyList<ImportFailureErrorSummary> FailureErrors,
    int Attempts,
    Guid? TrackId);

/// <summary>One error behind a failed song, for "See details".</summary>
public sealed record ImportFailureErrorSummary(
    string Code,
    string Message);
