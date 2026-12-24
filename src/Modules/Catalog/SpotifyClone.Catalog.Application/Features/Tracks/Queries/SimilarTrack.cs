namespace SpotifyClone.Catalog.Application.Features.Tracks.Queries;

/// <summary>How much a Track has in common with another one: the more, the higher the score. 0: nothing.</summary>
public sealed record SimilarTrack(
    Guid TrackId,
    IReadOnlyList<Guid> MainArtistIds,
    int Score);
