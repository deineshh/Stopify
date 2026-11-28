using MediatR;
using Microsoft.Extensions.Logging;
using SpotifyClone.Ingestion.Application.Abstractions.Services;
using SpotifyClone.Ingestion.Domain.Aggregates.ImportBatches.Events;

namespace SpotifyClone.Ingestion.Application.EventHandlers.ImportBatches;

internal sealed class ImportBatchProgressedDomainEventHandler(
    IIngestionNotificationClient notifications,
    ILogger<ImportBatchProgressedDomainEventHandler> logger)
    : INotificationHandler<ImportBatchProgressedDomainEvent>
{
    private readonly IIngestionNotificationClient _notifications = notifications;
    private readonly ILogger<ImportBatchProgressedDomainEventHandler> _logger = logger;

    public async Task Handle(
        ImportBatchProgressedDomainEvent notification,
        CancellationToken cancellationToken)
    {
        // A missed live update only delays the progress view; it must never fail the import step.
        try
        {
            await _notifications.SendImportBatchUpdatedAsync(
                notification.RequestedBy.Value,
                notification.Id.Value,
                cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Could not notify about import {BatchId}.", notification.Id.Value);
        }
    }
}
