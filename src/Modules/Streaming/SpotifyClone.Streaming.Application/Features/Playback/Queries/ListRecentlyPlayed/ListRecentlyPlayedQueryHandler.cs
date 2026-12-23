using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Primitives;
using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Queries;
using SpotifyClone.Shared.BuildingBlocks.Application.Pagination;
using SpotifyClone.Shared.BuildingBlocks.Application.Results;
using SpotifyClone.Shared.Kernel.IDs;
using SpotifyClone.Streaming.Application.Abstractions.Data;
using SpotifyClone.Streaming.Application.Errors;

namespace SpotifyClone.Streaming.Application.Features.Playback.Queries.ListRecentlyPlayed;

internal sealed class ListRecentlyPlayedQueryHandler(
    IPlaybackHistoryEntryReadService playbackHistoryEntryReadService,
    ICurrentUser currentUser)
    : IQueryHandler<ListRecentlyPlayedQuery, RecentlyPlayedContextList>
{
    private readonly IPlaybackHistoryEntryReadService _playbackHistoryEntryReadService = playbackHistoryEntryReadService;
    private readonly ICurrentUser _currentUser = currentUser;

    public async Task<Result<RecentlyPlayedContextList>> Handle(
        ListRecentlyPlayedQuery request,
        CancellationToken cancellationToken)
    {
        if (!_currentUser.IsAuthenticated)
        {
            return Result.Failure<RecentlyPlayedContextList>(PlaybackErrors.NotLoggedIn);
        }

        PagedList<RecentlyPlayedContextSummary> contexts = await _playbackHistoryEntryReadService.ListRecentContextsAsync(
            UserId.From(_currentUser.Id), request.Pagination, cancellationToken);

        return new RecentlyPlayedContextList(contexts);
    }
}
