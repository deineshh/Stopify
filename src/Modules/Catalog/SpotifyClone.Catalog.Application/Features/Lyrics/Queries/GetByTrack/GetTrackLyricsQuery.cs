using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Queries;

namespace SpotifyClone.Catalog.Application.Features.Lyrics.Queries.GetByTrack;

public sealed record GetTrackLyricsQuery(
    Guid TrackId)
    : IQuery<TrackLyricsDetails>;
