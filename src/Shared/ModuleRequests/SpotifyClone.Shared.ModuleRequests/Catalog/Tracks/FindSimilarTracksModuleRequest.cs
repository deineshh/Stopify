using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Queries;

namespace SpotifyClone.Shared.ModuleRequests.Catalog.Tracks;

/// <summary>Published tracks with the same artists, genres or moods, the most similar first.</summary>
public sealed record FindSimilarTracksModuleRequest(
    Guid TrackId,
    int Limit)
    : IQuery<IReadOnlyList<SimilarTrackModuleDto>>;
