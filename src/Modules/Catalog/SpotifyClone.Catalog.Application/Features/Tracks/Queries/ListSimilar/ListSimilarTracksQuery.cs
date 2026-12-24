using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Queries;

namespace SpotifyClone.Catalog.Application.Features.Tracks.Queries.ListSimilar;

/// <summary>
/// Published Tracks with the same Artists, Genres or Moods, the most similar first. Ones with
/// nothing in common come last, so a small catalog still has something to offer.
/// </summary>
public sealed record ListSimilarTracksQuery(
    Guid TrackId,
    int Limit)
    : IQuery<SimilarTrackList>;
