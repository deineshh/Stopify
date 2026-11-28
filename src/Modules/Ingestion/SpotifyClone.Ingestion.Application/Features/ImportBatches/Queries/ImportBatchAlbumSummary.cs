namespace SpotifyClone.Ingestion.Application.Features.ImportBatches.Queries;

public sealed record ImportBatchAlbumSummary(
    string Key,
    string Title,
    Guid? AlbumId,
    bool IsNew,
    string Status,
    IReadOnlyList<ImportFailureErrorSummary> PublishErrors);
