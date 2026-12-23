using SpotifyClone.Catalog.Application.Features.Artists.Queries;

namespace SpotifyClone.Api.Contracts.v1.Library.FollowedArtists.List;

public sealed record FollowedArtistResponse(
    ArtistSummary Artist,
    DateTimeOffset FollowedAtUtc);
