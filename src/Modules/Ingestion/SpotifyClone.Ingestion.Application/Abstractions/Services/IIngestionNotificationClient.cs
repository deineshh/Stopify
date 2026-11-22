namespace SpotifyClone.Ingestion.Application.Abstractions.Services;

/// <summary>Tells the user's open pages that something changed; they read the new state through the API.</summary>
public interface IIngestionNotificationClient
{
    Task SendImportPreviewUpdatedAsync(
        Guid userId,
        Guid previewId,
        CancellationToken cancellationToken = default);

    Task SendImportBatchUpdatedAsync(
        Guid userId,
        Guid batchId,
        CancellationToken cancellationToken = default);
}
