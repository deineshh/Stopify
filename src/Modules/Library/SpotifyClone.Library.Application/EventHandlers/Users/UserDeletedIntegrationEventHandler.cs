using MediatR;
using SpotifyClone.Library.Application.Abstractions;
using SpotifyClone.Library.Domain.Aggregates.FollowedArtists;
using SpotifyClone.Library.Domain.Aggregates.FollowedUsers;
using SpotifyClone.Library.Domain.Aggregates.SavedAlbums;
using SpotifyClone.Library.Domain.Aggregates.SavedPlaylists;
using SpotifyClone.Shared.IntegrationEvents.Accounts.Users;
using SpotifyClone.Shared.Kernel.IDs;

namespace SpotifyClone.Library.Application.EventHandlers.Users;

internal sealed class UserDeletedIntegrationEventHandler(
    ILibraryUnitOfWork unit)
    : INotificationHandler<UserDeletedIntegrationEvent>
{
    private readonly ILibraryUnitOfWork _unit = unit;

    public async Task Handle(
        UserDeletedIntegrationEvent notification,
        CancellationToken cancellationToken)
    {
        var userId = UserId.From(notification.Id);

        IEnumerable<SavedAlbum> savedAlbums = await _unit.SavedAlbums.GetAllByUserAsync(
            userId, cancellationToken);
        await _unit.SavedAlbums.DeleteAllAsync(savedAlbums, cancellationToken);

        IEnumerable<SavedPlaylist> savedPlaylists = await _unit.SavedPlaylists.GetAllByUserAsync(
            userId, cancellationToken);
        await _unit.SavedPlaylists.DeleteAllAsync(savedPlaylists, cancellationToken);

        IEnumerable<FollowedArtist> followedArtists = await _unit.FollowedArtists.GetAllByUserAsync(
            userId, cancellationToken);
        await _unit.FollowedArtists.DeleteAllAsync(followedArtists, cancellationToken);

        IEnumerable<FollowedUser> followedUsers = await _unit.FollowedUsers.GetAllByUserAsync(
            userId, cancellationToken);
        await _unit.FollowedUsers.DeleteAllAsync(followedUsers, cancellationToken);

        await _unit.CommitAsync(cancellationToken);
    }
}
