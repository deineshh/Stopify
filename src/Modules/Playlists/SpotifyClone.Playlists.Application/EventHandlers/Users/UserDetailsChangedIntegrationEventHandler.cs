using MediatR;
using SpotifyClone.Playlists.Application.Abstractions;
using SpotifyClone.Shared.IntegrationEvents.Accounts.Users;

namespace SpotifyClone.Playlists.Application.EventHandlers.Users;

/// <summary>A playlist shows the names of its owner and collaborators.</summary>
internal sealed class UserDetailsChangedIntegrationEventHandler(
    IPlaylistsUnitOfWork unit)
    : INotificationHandler<UserDetailsChangedIntegrationEvent>
{
    private readonly IPlaylistsUnitOfWork _unit = unit;

    public Task Handle(
        UserDetailsChangedIntegrationEvent notification,
        CancellationToken cancellationToken)
        => _unit.UserReferences.RenameAsync(
            notification.Id, notification.Name, cancellationToken);
}
