using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Queries;
using SpotifyClone.Shared.BuildingBlocks.Application.Results;
using SpotifyClone.Shared.Kernel.IDs;
using SpotifyClone.Streaming.Application.Abstractions.Data;

namespace SpotifyClone.Streaming.Application.Features.Playback.Queries.ListMostPlayed;

internal sealed class ListMostPlayedTracksQueryHandler(
    IPlaybackHistoryEntryReadService playbackHistoryEntryReadService)
    : IQueryHandler<ListMostPlayedTracksQuery, TrackPlaysList>
{
    /// <summary>What counts as lately: an old hit makes room for what people listen to now.</summary>
    private static readonly TimeSpan RecentPeriod = TimeSpan.FromDays(28);

    private readonly IPlaybackHistoryEntryReadService _playbackHistoryEntryReadService = playbackHistoryEntryReadService;

    public async Task<Result<TrackPlaysList>> Handle(
        ListMostPlayedTracksQuery request,
        CancellationToken cancellationToken)
    {
        if (request.TrackIds?.Count == 0)
        {
            return new TrackPlaysList([]);
        }

        IReadOnlyList<TrackPlaysSummary> tracks = await _playbackHistoryEntryReadService.ListMostPlayedTracksAsync(
            request.TrackIds?.Select(id => TrackId.From(id)).ToList(),
            DateTimeOffset.UtcNow - RecentPeriod,
            request.Limit,
            cancellationToken);

        return new TrackPlaysList(tracks);
    }
}
