using SpotifyClone.Ingestion.Application.Features.ImportPreviews.Queries;

namespace SpotifyClone.Ingestion.Application.Abstractions.Services;

/// <summary>Short-lived storage for previews: they exist only until the user saves the form.</summary>
public interface IImportPreviewStore
{
    Task SaveAsync(
        ImportPreviewDetails preview,
        CancellationToken cancellationToken = default);

    Task<ImportPreviewDetails?> GetAsync(
        Guid previewId,
        CancellationToken cancellationToken = default);
}
