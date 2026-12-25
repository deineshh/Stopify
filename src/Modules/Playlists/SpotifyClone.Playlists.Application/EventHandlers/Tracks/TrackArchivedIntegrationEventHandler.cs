using MediatR;
using Microsoft.Extensions.Logging;
using SpotifyClone.Playlists.Application.Abstractions;
using SpotifyClone.Playlists.Domain.Aggregates.Playlists;
using SpotifyClone.Playlists.Domain.Aggregates.Playlists.Enums;
using SpotifyClone.Playlists.Domain.Aggregates.Playlists.ValueObjects;

using SpotifyClone.Shared.IntegrationEvents.Catalog.Tracks;
using SpotifyClone.Shared.Kernel.IDs;

namespace SpotifyClone.Playlists.Application.EventHandlers.Tracks;

internal sealed class TrackArchivedIntegrationEventHandler(
    IPlaylistsUnitOfWork unit,
    ILogger<TrackArchivedIntegrationEventHandler> logger)
    : INotificationHandler<TrackArchivedIntegrationEvent>
{
    private readonly IPlaylistsUnitOfWork _unit = unit;

    private readonly ILogger<TrackArchivedIntegrationEventHandler> _logger = logger;

    public async Task Handle(
        TrackArchivedIntegrationEvent notification,
        CancellationToken cancellationToken)
    {
        if (!await _unit.TrackReferences.ExistsAsync(notification.Id, cancellationToken))
        {
            _logger.LogError(
                "Track {TrackId} was not found in the Playlists module.",
                notification.Id);
            throw new InvalidOperationException(
                $"Track {notification.Id} was not found in the Playlists module.");
        }

        await _unit.TrackReferences.MarkAsArchivedAsync(notification.Id, cancellationToken);

        if (notification.ArchivedByUserId is Guid userId &&
            await _unit.UserReferences.ExistsAsync(userId, cancellationToken))
        {
            await AddToArchivedTracksAsync(
                TrackId.From(notification.Id), UserId.From(userId), cancellationToken);
        }

        await _unit.CommitAsync(cancellationToken);
    }

    private async Task AddToArchivedTracksAsync(
        TrackId trackId,
        UserId ownerId,
        CancellationToken cancellationToken = default)
    {
        Playlist? playlist = await _unit.Playlists.GetArchivedTracksAsync(ownerId, cancellationToken);
        if (playlist is null)
        {
            playlist = Playlist.CreateSystemPlaylist(
                PlaylistId.New(),
                ownerId,
                "Archived Tracks",
                null,
                PlaylistType.ArchivedTracks);

            await _unit.Playlists.AddAsync(playlist, cancellationToken);
        }

        if (playlist.Tracks.All(t => t.Id != trackId))
        {
            playlist.AddTrack(trackId, ownerId, true);
        }
    }
}
