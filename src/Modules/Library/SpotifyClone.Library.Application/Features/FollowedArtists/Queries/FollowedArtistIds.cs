namespace SpotifyClone.Library.Application.Features.FollowedArtists.Queries;

public sealed record FollowedArtistIds(
    IReadOnlyList<Guid> ArtistIds);
