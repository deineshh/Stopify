using MediatR;
using SpotifyClone.Streaming.Application.Abstractions.Services;
using SpotifyClone.Streaming.Domain.Aggregates.PlaybackSessions.Events;

namespace SpotifyClone.Streaming.Application.EventHandlers.PlaybackSessions;

internal sealed class PlaybackQueueChangedDomainEventHandler(
    IStreamingNotificationClient notificationClient)
    : INotificationHandler<PlaybackQueueChangedDomainEvent>
{
    private readonly IStreamingNotificationClient _notificationClient = notificationClient;

    public Task Handle(
        PlaybackQueueChangedDomainEvent notification,
        CancellationToken cancellationToken)
        => _notificationClient.SendPlaybackChangedSignalAsync(
            notification.UserId, exceptDeviceId: null, cancellationToken);
}
