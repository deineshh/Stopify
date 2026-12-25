using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Queries;
using SpotifyClone.Shared.BuildingBlocks.Application.Results;
using SpotifyClone.Shared.Kernel.IDs;
using SpotifyClone.Streaming.Application.Abstractions.Data;
using SpotifyClone.Streaming.Application.Abstractions.Services;

namespace SpotifyClone.Streaming.Application.Features.Playback.Queries.ListActivity;

internal sealed class ListUserActivityQueryHandler(
    IPlaybackHistoryEntryReadService playbackHistoryEntryReadService,
    IPlaybackSessionReadService playbackSessionReadService,
    IConnectedDeviceRegistry connectedDevices)
    : IQueryHandler<ListUserActivityQuery, UserActivityList>
{
    private const int MaxUsers = 50;
    private static readonly TimeSpan _shownFor = TimeSpan.FromDays(30);

    private readonly IPlaybackHistoryEntryReadService _playbackHistoryEntryReadService = playbackHistoryEntryReadService;
    private readonly IPlaybackSessionReadService _playbackSessionReadService = playbackSessionReadService;
    private readonly IConnectedDeviceRegistry _connectedDevices = connectedDevices;

    public async Task<Result<UserActivityList>> Handle(
        ListUserActivityQuery request,
        CancellationToken cancellationToken)
    {
        if (request.UserIds.Count == 0)
        {
            return new UserActivityList([]);
        }

        IReadOnlyList<UserActivitySummary> lastPlayed = await _playbackHistoryEntryReadService.ListLastPlayedAsync(
            [.. request.UserIds.Select(UserId.From)],
            DateTimeOffset.UtcNow - _shownFor,
            MaxUsers,
            cancellationToken);

        List<UserActivitySummary> activities = [];
        foreach (UserActivitySummary activity in lastPlayed)
        {
            activities.Add(await GetPlayingAsync(UserId.From(activity.UserId), cancellationToken) ?? activity);
        }

        return new UserActivityList([.. activities
            .OrderByDescending(a => a.IsPlaying)
            .ThenByDescending(a => a.PlayedAtUtc)]);
    }

    /// <summary>Null when they aren't listening.</summary>
    private async Task<UserActivitySummary?> GetPlayingAsync(UserId userId, CancellationToken cancellationToken)
    {
        PlaybackSessionDetails? session = await _playbackSessionReadService.GetDetails(userId, cancellationToken);

        // A device that lost its connection can't say that it stopped.
        return session is { IsPlaying: true, TrackId: Guid trackId } &&
            _connectedDevices.GetAllByUserId(userId).Any(d => d.Id == session.DeviceId)
            ? new UserActivitySummary(userId.Value, trackId, session.UpdatedAtUtc, IsPlaying: true)
            : null;
    }
}
