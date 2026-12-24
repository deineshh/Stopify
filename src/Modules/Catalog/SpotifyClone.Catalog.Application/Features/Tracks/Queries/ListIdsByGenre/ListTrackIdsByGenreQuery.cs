using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Queries;

namespace SpotifyClone.Catalog.Application.Features.Tracks.Queries.ListIdsByGenre;

/// <summary>All the published Tracks of a Genre, the last released first.</summary>
public sealed record ListTrackIdsByGenreQuery(
    Guid GenreId)
    : IQuery<TrackIdList>;
