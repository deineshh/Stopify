using SpotifyClone.Playlists.Application.Abstractions;
using SpotifyClone.Playlists.Application.Abstractions.Data;
using SpotifyClone.Playlists.Domain.Aggregates.Playlists;
using SpotifyClone.Shared.BuildingBlocks.Application.Outbox;
using SpotifyClone.Shared.IntegrationEvents.Playlists;

namespace SpotifyClone.Playlists.Application.Features.Playlists.Commands;

/// <summary>
/// The generated cover (first four track covers) can change when songs are added, removed or
/// moved. The order is taken from the aggregate itself, before and after the change: the
/// database still has the old order until the command is committed.
/// </summary>
internal static class GeneratedCoverChange
{
    public static List<Guid> TrackIdsInOrder(Playlist playlist)
        => [.. playlist.Tracks.OrderBy(t => t.Position).Select(t => t.Id.Value)];

    public static async Task QueueIfChangedAsync(
        IPlaylistsUnitOfWork unit,
        IPlaylistReadService playlistReadService,
        Playlist playlist,
        List<Guid> trackIdsBefore,
        CancellationToken cancellationToken)
    {
        IReadOnlyList<Guid> coversBefore = await playlistReadService.GetGeneratedCoverImageIdsAsync(
            trackIdsBefore, cancellationToken);
        IReadOnlyList<Guid> coversAfter = await playlistReadService.GetGeneratedCoverImageIdsAsync(
            TrackIdsInOrder(playlist), cancellationToken);

        if (coversBefore.SequenceEqual(coversAfter))
        {
            return;
        }

        var integrationEvent = new PlaylistGeneratedCoverUpdatedIntegrationEvent(
            playlist.Id.Value,
            coversAfter);
        var message = OutboxMessage.FromIntegrationEvent(integrationEvent);
        await unit.OutboxMessages.AddAsync(message, cancellationToken);
    }
}
