using MediatR;
using Microsoft.Extensions.Logging;
using SpotifyClone.Ingestion.Application.Abstractions;
using SpotifyClone.Ingestion.Application.Jobs;
using SpotifyClone.Ingestion.Application.Services;
using SpotifyClone.Ingestion.Domain.Aggregates.ImportBatches;
using SpotifyClone.Ingestion.Domain.Aggregates.ImportBatches.Enums;
using SpotifyClone.Ingestion.Domain.Aggregates.ImportBatches.ValueObjects;
using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Services;
using SpotifyClone.Shared.IntegrationEvents.Catalog.Tracks;

namespace SpotifyClone.Ingestion.Application.EventHandlers.Catalog;

/// <summary>Catalog could not attach the converted audio to the song's track.</summary>
internal sealed class LinkTrackToAudioFailedIntegrationEventHandler(
    IIngestionUnitOfWork unit,
    IBackgroundJobService jobService,
    ILogger<LinkTrackToAudioFailedIntegrationEventHandler> logger)
    : INotificationHandler<LinkTrackToAudioFailedIntegrationEvent>
{
    private readonly IIngestionUnitOfWork _unit = unit;
    private readonly IBackgroundJobService _jobService = jobService;
    private readonly ILogger<LinkTrackToAudioFailedIntegrationEventHandler> _logger = logger;

    public async Task Handle(
        LinkTrackToAudioFailedIntegrationEvent notification,
        CancellationToken cancellationToken)
    {
        // Runs inside another module's outbox processing: an error here must not fail their message.
        try
        {
            ImportBatch? batch = await _unit.ImportBatches.GetByAudioAssetIdAsync(notification.AudioId, cancellationToken);
            ImportFailure failure = ImportFailures.From(
                ImportFailureStage.AudioLink,
                "Couldn't attach the audio to the song.",
                [.. notification.Errors]);
            if (batch is null || !batch.MarkItemFailedByAudio(notification.AudioId, failure))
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
            _logger.LogError(ex, "Ingestion could not handle {Event}.", nameof(LinkTrackToAudioFailedIntegrationEvent));
        }
    }
}
