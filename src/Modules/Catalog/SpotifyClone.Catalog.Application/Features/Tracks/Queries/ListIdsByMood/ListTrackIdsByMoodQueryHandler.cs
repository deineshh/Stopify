using SpotifyClone.Catalog.Application.Abstractions.Data;
using SpotifyClone.Catalog.Application.Errors;
using SpotifyClone.Catalog.Domain.Aggregates.Moods.ValueObjects;
using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Queries;
using SpotifyClone.Shared.BuildingBlocks.Application.Results;

namespace SpotifyClone.Catalog.Application.Features.Tracks.Queries.ListIdsByMood;

internal sealed class ListTrackIdsByMoodQueryHandler(
    IMoodReadService moodReadService,
    ITrackReadService trackReadService)
    : IQueryHandler<ListTrackIdsByMoodQuery, TrackIdList>
{
    private readonly IMoodReadService _moodReadService = moodReadService;
    private readonly ITrackReadService _trackReadService = trackReadService;

    public async Task<Result<TrackIdList>> Handle(
        ListTrackIdsByMoodQuery request,
        CancellationToken cancellationToken)
    {
        var moodId = MoodId.From(request.MoodId);
        if (!await _moodReadService.ExistsAsync(moodId, cancellationToken))
        {
            return Result.Failure<TrackIdList>(MoodErrors.NotFound);
        }

        return new TrackIdList(
            await _trackReadService.GetPublishedIdsByMoodAsync(moodId, cancellationToken));
    }
}
