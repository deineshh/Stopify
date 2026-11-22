namespace SpotifyClone.Ingestion.Application.Features.ImportBatches.Queries;

public sealed record ImportBatchSummary(
    Guid Id,
    string Status,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset? CompletedAtUtc,
    int SongCount,
    int ReadyCount,
    int FailedCount,
    IReadOnlyList<string> AlbumTitles);
