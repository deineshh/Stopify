using MediatR;
using SpotifyClone.Playlists.Application.Abstractions;
using SpotifyClone.Shared.IntegrationEvents.Accounts.Users;

namespace SpotifyClone.Playlists.Application.EventHandlers.Users;

/// <summary>A playlist shows the photos of its collaborators.</summary>
internal sealed class UserAvatarChangedIntegrationEventHandler(
    IPlaylistsUnitOfWork unit)
    : INotificationHandler<UserAvatarChangedIntegrationEvent>
{
    private readonly IPlaylistsUnitOfWork _unit = unit;

    public Task Handle(
        UserAvatarChangedIntegrationEvent notification,
        CancellationToken cancellationToken)
        => _unit.UserReferences.ChangeAvatarAsync(
            notification.Id, notification.AvatarImageId, cancellationToken);
}
