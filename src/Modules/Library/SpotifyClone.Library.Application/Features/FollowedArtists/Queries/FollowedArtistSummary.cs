namespace SpotifyClone.Library.Application.Features.FollowedArtists.Queries;

public sealed record FollowedArtistSummary(
    Guid ArtistId,
    DateTimeOffset FollowedAtUtc);
