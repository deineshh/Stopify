using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Queries;

namespace SpotifyClone.Catalog.Application.Features.Lyrics.Queries.Suggest;

public sealed record SuggestTrackLyricsQuery(
    Guid TrackId)
    : IQuery<LyricsSuggestion>;
