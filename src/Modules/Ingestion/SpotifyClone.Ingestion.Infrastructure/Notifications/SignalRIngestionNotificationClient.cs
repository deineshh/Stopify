using Microsoft.AspNetCore.SignalR;
using SpotifyClone.Ingestion.Application.Abstractions.Services;

namespace SpotifyClone.Ingestion.Infrastructure.Notifications;

internal sealed class SignalRIngestionNotificationClient(
    IHubContext<IngestionHub> hubContext)
    : IIngestionNotificationClient
{
    private readonly IHubContext<IngestionHub> _hubContext = hubContext;

    public Task SendImportPreviewUpdatedAsync(
        Guid userId,
        Guid previewId,
        CancellationToken cancellationToken = default)
        => _hubContext.Clients
            .User(userId.ToString())
            .SendAsync("ImportPreviewUpdated", previewId, cancellationToken);

    public Task SendImportBatchUpdatedAsync(
        Guid userId,
        Guid batchId,
        CancellationToken cancellationToken = default)
        => _hubContext.Clients
            .User(userId.ToString())
            .SendAsync("ImportBatchUpdated", batchId, cancellationToken);
}
