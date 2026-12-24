using MediatR;
using SpotifyClone.Shared.IntegrationEvents.Accounts.Users;
using SpotifyClone.Shared.Kernel.IDs;
using SpotifyClone.Streaming.Application.Abstractions;
using SpotifyClone.Streaming.Domain.Aggregates.PlaybackHistoryEntries;

namespace SpotifyClone.Streaming.Application.EventHandlers.Users;

internal sealed class UserDeletedIntegrationEventHandler(
    IStreamingUnitOfWork unit)
    : INotificationHandler<UserDeletedIntegrationEvent>
{
    private readonly IStreamingUnitOfWork _unit = unit;

    public async Task Handle(
        UserDeletedIntegrationEvent notification,
        CancellationToken cancellationToken)
    {
        var userId = UserId.From(notification.Id);

        IEnumerable<PlaybackHistoryEntry> history = await _unit.PlaybackHistoryEntries.GetAllByUserAsync(
            userId, cancellationToken);
        await _unit.PlaybackHistoryEntries.DeleteAllAsync(history, cancellationToken);

        await _unit.PlaybackSessions.DeleteSessionAsync(userId, cancellationToken);
        await _unit.PlaybackSessions.DeleteQueueAsync(userId, cancellationToken);

        await _unit.CommitAsync(cancellationToken);
    }
}
