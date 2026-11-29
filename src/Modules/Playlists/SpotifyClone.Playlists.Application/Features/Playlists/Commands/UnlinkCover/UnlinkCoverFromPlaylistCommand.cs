using SpotifyClone.Playlists.Application.Abstractions;

namespace SpotifyClone.Playlists.Application.Features.Playlists.Commands.UnlinkCover;

public sealed record UnlinkCoverFromPlaylistCommand(
    Guid PlaylistId)
    : IPlaylistsPersistentCommand<UnlinkCoverFromPlaylistCommandResult>;
