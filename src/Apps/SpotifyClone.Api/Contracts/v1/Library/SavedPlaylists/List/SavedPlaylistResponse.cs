using SpotifyClone.Playlists.Application.Features.Playlists.Queries;

namespace SpotifyClone.Api.Contracts.v1.Library.SavedPlaylists.List;

public sealed record SavedPlaylistResponse(
    PlaylistSummary Playlist,
    DateTimeOffset SavedAtUtc);
