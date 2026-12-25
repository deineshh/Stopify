using SpotifyClone.Playlists.Application.Abstractions;

namespace SpotifyClone.Playlists.Application.Features.Playlists.Commands.AddTracks;

/// <summary>Adds the Tracks of an Album or another Playlist, in order. Ones the Playlist has already are left out.</summary>
public sealed record AddTracksToPlaylistCommand(
    Guid PlaylistId,
    IReadOnlyList<Guid> TrackIds)
    : IPlaylistsPersistentCommand<AddTracksToPlaylistCommandResult>;
