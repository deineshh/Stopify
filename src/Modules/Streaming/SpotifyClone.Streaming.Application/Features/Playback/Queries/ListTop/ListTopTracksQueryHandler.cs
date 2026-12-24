using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Primitives;
using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Queries;
using SpotifyClone.Shared.BuildingBlocks.Application.Results;
using SpotifyClone.Shared.Kernel.IDs;
using SpotifyClone.Streaming.Application.Abstractions.Data;
using SpotifyClone.Streaming.Application.Errors;

namespace SpotifyClone.Streaming.Application.Features.Playback.Queries.ListTop;

internal sealed class ListTopTracksQueryHandler(
    IPlaybackHistoryEntryReadService playbackHistoryEntryReadService,
    ICurrentUser currentUser)
    : IQueryHandler<ListTopTracksQuery, TrackPlaysList>
{
    private static readonly TimeSpan _recentPeriod = TimeSpan.FromDays(28);

    private readonly IPlaybackHistoryEntryReadService _playbackHistoryEntryReadService = playbackHistoryEntryReadService;
    private readonly ICurrentUser _currentUser = currentUser;

    public async Task<Result<TrackPlaysList>> Handle(
        ListTopTracksQuery request,
        CancellationToken cancellationToken)
    {
        if (!_currentUser.IsAuthenticated)
        {
            return Result.Failure<TrackPlaysList>(PlaybackErrors.NotLoggedIn);
        }

        IReadOnlyList<TrackPlaysSummary> tracks = await _playbackHistoryEntryReadService.ListMostPlayedTracksByUserAsync(
            UserId.From(_currentUser.Id),
            DateTimeOffset.UtcNow - _recentPeriod,
            request.Limit,
            cancellationToken);

        return new TrackPlaysList([.. tracks.Where(t => t.RecentPlays > 0)]);
    }
}
