using SpotifyClone.Catalog.Application.Features.Artists.Queries;
using SpotifyClone.Catalog.Application.Features.Tracks.Queries;
using SpotifyClone.Catalog.Domain.Aggregates.Tracks.Enums;
using SpotifyClone.Shared.Kernel.IDs;

namespace SpotifyClone.Catalog.Application.Tests.Features.Lyrics;

internal static class LyricsTestData
{
    public static TrackDetails Track(TrackId id, params ArtistSummary[] mainArtists)
        => new(
            id.Value, "Track", TimeSpan.FromSeconds(180), null, false, TrackStatus.Published.Value,
            null, null, mainArtists, [], [], []);

    public static ArtistSummary Artist(string name = "Artist", Guid? ownerId = null, string status = "verified")
        => new(Guid.NewGuid(), name, status, ownerId, null);
}
