using SpotifyClone.Shared.BuildingBlocks.Application.Pagination;

namespace SpotifyClone.Streaming.Application.Features.Playback.Queries;

public sealed record RecentlyPlayedContextList(
    PagedList<RecentlyPlayedContextSummary> Contexts);
