using MediatR;
using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Services;
using SpotifyClone.Shared.IntegrationEvents.Streaming.AudioAssets;
using SpotifyClone.Streaming.Application.Jobs;
using SpotifyClone.Streaming.Domain.Aggregates.AudioAssets.Events;

namespace SpotifyClone.Streaming.Application.EventHandlers.AudioAssets;

internal sealed class AudioAssetCreatedDomainEventHandler(
    IPublisher publisher,
    IBackgroundJobService jobService)
    : INotificationHandler<AudioAssetCreatedDomainEvent>
{
    private readonly IPublisher _publisher = publisher;
    private readonly IBackgroundJobService _jobService = jobService;

    public async Task Handle(
        AudioAssetCreatedDomainEvent notification,
        CancellationToken cancellationToken)
    {
        var integrationEvent = new AudioUploadStartedIntegrationEvent(
            notification.AudioAssetId.Value,
            notification.TrackId.Value,
            notification.Duration
        );

        await _publisher.Publish(integrationEvent, cancellationToken);

        Guid audioId = notification.AudioAssetId.Value;

        _jobService.Enqueue<AudioConversionJob>(
            BackgroundJobQueues.Media,
            job => job.ProcessAsync(audioId, CancellationToken.None));
    }
}
