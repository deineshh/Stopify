using SpotifyClone.Catalog.Application.Features.Albums.Queries;
using SpotifyClone.Playlists.Application.Features.Playlists.Queries;

namespace SpotifyClone.Api.Contracts.v1.Streaming.Playback.ListRecentlyPlayed;

/// <summary>An album or a playlist, as <c>ContextType</c> says; the other one is null.</summary>
public sealed record RecentlyPlayedResponse(
    string ContextType,
    DateTimeOffset PlayedAtUtc,
    AlbumSummary? Album,
    PlaylistSummary? Playlist);
