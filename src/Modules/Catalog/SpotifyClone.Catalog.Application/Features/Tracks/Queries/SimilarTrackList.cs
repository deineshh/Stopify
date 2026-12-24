namespace SpotifyClone.Catalog.Application.Features.Tracks.Queries;

public sealed record SimilarTrackList(
    IReadOnlyList<SimilarTrack> Tracks);
