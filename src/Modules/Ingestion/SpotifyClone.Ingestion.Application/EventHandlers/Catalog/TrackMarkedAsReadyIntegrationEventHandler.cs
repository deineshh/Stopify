using MediatR;
using Microsoft.Extensions.Logging;
using SpotifyClone.Ingestion.Application.Abstractions;
using SpotifyClone.Ingestion.Application.Jobs;
using SpotifyClone.Ingestion.Domain.Aggregates.ImportBatches;
using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Services;
using SpotifyClone.Shared.IntegrationEvents.Catalog.Tracks;

namespace SpotifyClone.Ingestion.Application.EventHandlers.Catalog;

/// <summary>A song is playable: its audio is converted and its track is ready to publish.</summary>
internal sealed class TrackMarkedAsReadyIntegrationEventHandler(
    IIngestionUnitOfWork unit,
    IBackgroundJobService jobService,
    ILogger<TrackMarkedAsReadyIntegrationEventHandler> logger)
    : INotificationHandler<TrackMarkedAsReadyIntegrationEvent>
{
    private readonly IIngestionUnitOfWork _unit = unit;
    private readonly IBackgroundJobService _jobService = jobService;
    private readonly ILogger<TrackMarkedAsReadyIntegrationEventHandler> _logger = logger;

    public async Task Handle(
        TrackMarkedAsReadyIntegrationEvent notification,
        CancellationToken cancellationToken)
    {
        // Runs inside another module's outbox processing: an error here must not fail their message.
        try
        {
            ImportBatch? batch = await _unit.ImportBatches.GetByTrackIdAsync(notification.TrackId, cancellationToken);
            if (batch is null || !batch.MarkItemReady(notification.TrackId))
            {
                return;
            }

            await _unit.CommitAsync(cancellationToken);

            Guid batchId = batch.Id.Value;
            _jobService.Enqueue<ImportBatchJob>(
                BackgroundJobQueues.Ingestion,
                job => job.RunAsync(batchId, CancellationToken.None));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ingestion could not handle {Event}.", nameof(TrackMarkedAsReadyIntegrationEvent));
        }
    }
}
