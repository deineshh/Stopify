using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Queries;

namespace SpotifyClone.Catalog.Application.Features.Lyrics.Queries.ListByTracks;

public sealed record ListTrackLyricsQuery(
    IEnumerable<Guid> TrackIds)
    : IQuery<IReadOnlyList<TrackLyricsDetails>>;
