using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Queries;
using SpotifyClone.Shared.BuildingBlocks.Application.Pagination;

namespace SpotifyClone.Streaming.Application.Features.Playback.Queries.ListRecentlyPlayed;

public sealed record ListRecentlyPlayedQuery(
    PaginationParams Pagination)
    : IQuery<RecentlyPlayedContextList>;
