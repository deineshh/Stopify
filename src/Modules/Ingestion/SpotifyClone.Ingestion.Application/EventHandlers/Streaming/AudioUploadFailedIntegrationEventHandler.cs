using MediatR;
using Microsoft.Extensions.Logging;
using SpotifyClone.Ingestion.Application.Abstractions;
using SpotifyClone.Ingestion.Application.Jobs;
using SpotifyClone.Ingestion.Application.Services;
using SpotifyClone.Ingestion.Domain.Aggregates.ImportBatches;
using SpotifyClone.Ingestion.Domain.Aggregates.ImportBatches.Enums;
using SpotifyClone.Ingestion.Domain.Aggregates.ImportBatches.ValueObjects;
using SpotifyClone.Shared.BuildingBlocks.Application.Errors;
using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Services;
using SpotifyClone.Shared.IntegrationEvents.Streaming.AudioAssets;

namespace SpotifyClone.Ingestion.Application.EventHandlers.Streaming;

/// <summary>Streaming could not convert a song's audio.</summary>
internal sealed class AudioUploadFailedIntegrationEventHandler(
    IIngestionUnitOfWork unit,
    IBackgroundJobService jobService,
    ILogger<AudioUploadFailedIntegrationEventHandler> logger)
    : INotificationHandler<AudioUploadFailedIntegrationEvent>
{
    private readonly IIngestionUnitOfWork _unit = unit;
    private readonly IBackgroundJobService _jobService = jobService;
    private readonly ILogger<AudioUploadFailedIntegrationEventHandler> _logger = logger;

    public async Task Handle(
        AudioUploadFailedIntegrationEvent notification,
        CancellationToken cancellationToken)
    {
        // Runs inside another module's outbox processing: an error here must not fail their message.
        try
        {
            ImportBatch? batch = await _unit.ImportBatches.GetByTrackIdAsync(notification.TrackId, cancellationToken);
            ImportFailure failure = ImportFailures.From(
                ImportFailureStage.Conversion,
                "Couldn't convert the audio for streaming.",
                new Error("Streaming.ConversionFailed", notification.Reason));
            if (batch is null || !batch.MarkItemFailedByTrack(notification.TrackId, failure))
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
            _logger.LogError(ex, "Ingestion could not handle {Event}.", nameof(AudioUploadFailedIntegrationEvent));
        }
    }
}
