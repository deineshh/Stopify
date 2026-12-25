using MediatR;
using SpotifyClone.Streaming.Application.Abstractions.Services;
using SpotifyClone.Streaming.Domain.Aggregates.PlaybackSessions.Events;

namespace SpotifyClone.Streaming.Application.EventHandlers.PlaybackSessions;

internal sealed class PlaybackChangedDomainEventHandler(
    IStreamingNotificationClient notificationClient)
    : INotificationHandler<PlaybackChangedDomainEvent>
{
    private readonly IStreamingNotificationClient _notificationClient = notificationClient;

    public Task Handle(
        PlaybackChangedDomainEvent notification,
        CancellationToken cancellationToken)
        => _notificationClient.SendPlaybackChangedSignalAsync(
            notification.UserId, notification.DeviceId, cancellationToken);
}
