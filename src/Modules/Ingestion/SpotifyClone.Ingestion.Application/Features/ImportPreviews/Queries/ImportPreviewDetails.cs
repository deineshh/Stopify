using SpotifyClone.Ingestion.Application.Features.ImportBatches.Queries;

namespace SpotifyClone.Ingestion.Application.Features.ImportPreviews.Queries;

/// <summary>What the links pasted into the form turned out to contain. Kept in Redis for an hour.</summary>
public sealed record ImportPreviewDetails(
    Guid PreviewId,
    Guid RequestedBy,
    string Status,
    IReadOnlyList<ImportPreviewItem> Items,
    IReadOnlyList<ImportPreviewError> Errors,
    ImportReferenceResolutions? Resolutions)
{
    public const string Reading = "reading";
    public const string Ready = "ready";
}
