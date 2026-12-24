using SpotifyClone.Catalog.Application.Features.Albums.Queries;
using SpotifyClone.Catalog.Application.Features.Artists.Queries;
using SpotifyClone.Playlists.Application.Features.Playlists.Queries;

namespace SpotifyClone.Api.Contracts.v1.Streaming.Playback.ListRecentlyPlayed;

/// <summary>An album, a playlist or an artist, as <c>ContextType</c> says; the other ones are null.</summary>
public sealed record RecentlyPlayedResponse(
    string ContextType,
    DateTimeOffset PlayedAtUtc,
    AlbumSummary? Album,
    PlaylistSummary? Playlist,
    ArtistSummary? Artist);
