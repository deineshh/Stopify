using MediatR;
using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Services;
using SpotifyClone.Streaming.Application.Jobs;
using SpotifyClone.Streaming.Domain.Aggregates.ImageAssets.Events;

namespace SpotifyClone.Streaming.Application.EventHandlers.ImageAssets;

internal sealed class ImageAssetCreatedDomainEventHandler(
    IBackgroundJobService jobService)
    : INotificationHandler<ImageAssetCreatedDomainEvent>
{
    private readonly IBackgroundJobService _jobService = jobService;

    public Task Handle(
        ImageAssetCreatedDomainEvent notification,
        CancellationToken cancellationToken)
    {
        Guid imageId = notification.ImageId.Value;

        _jobService.Enqueue<ImageConversionJob>(
            BackgroundJobQueues.Media,
            job => job.ProcessAsync(imageId, CancellationToken.None));

        return Task.CompletedTask;
    }
}
