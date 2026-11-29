using SpotifyClone.Catalog.Application.Abstractions.Data;
using SpotifyClone.Catalog.Application.Errors;
using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Queries;
using SpotifyClone.Shared.BuildingBlocks.Application.Pagination;
using SpotifyClone.Shared.BuildingBlocks.Application.Results;
using SpotifyClone.Shared.Kernel.IDs;

namespace SpotifyClone.Catalog.Application.Features.Tracks.Queries.ListByIds;

/// <summary>
/// Track summaries by ID, like GetTrackSummary for many tracks at once (so no ownership check:
/// the old one read the current user's ID even for guests and threw a 500).
/// </summary>
internal sealed class ListTracksByIdsQueryHandler(
    ITrackReadService trackReadService)
    : IQueryHandler<ListTracksByIdsQuery, TrackList>
{
    private readonly ITrackReadService _trackReadService = trackReadService;

    public async Task<Result<TrackList>> Handle(
        ListTracksByIdsQuery request,
        CancellationToken cancellationToken)
    {
        List<Guid> requestedIds = [.. request.TrackIds];

        IEnumerable<TrackSummary> tracks = await _trackReadService.GetAllByIdsAsync(
            requestedIds.Select(id => TrackId.From(id)), cancellationToken);
        if (tracks is null)
        {
            return Result.Failure<TrackList>(TrackErrors.NotFound);
        }

        // The database returns them in any order: give them back in the order asked for
        // (a playback queue or a playlist depends on it). Unknown IDs are left out.
        var tracksById = tracks.ToDictionary(t => t.Id);
        List<TrackSummary> ordered = [.. requestedIds
            .Where(tracksById.ContainsKey)
            .Select(id => tracksById[id])];

        // One page holding the whole list.
        return new TrackList(new PagedList<TrackSummary>(
            ordered, count: ordered.Count, page: 1, pageSize: ordered.Count));
    }
}
