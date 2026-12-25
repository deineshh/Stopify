using SpotifyClone.Catalog.Application.Features.Artists.Queries;

namespace SpotifyClone.Catalog.Application.Features.Tracks.Queries;

public sealed record AlbumTrackSummary(
    Guid Id,
    string Title,
    bool ContainsExplicitContent,
    string Status,
    TimeSpan? Duration,
    int Position,
    IEnumerable<ArtistSummary> MainArtists,
    IEnumerable<ArtistSummary> FeaturedArtists);
