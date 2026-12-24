using SpotifyClone.Catalog.Application.Abstractions.Data;
using SpotifyClone.Catalog.Application.Errors;
using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Queries;
using SpotifyClone.Shared.BuildingBlocks.Application.Results;
using SpotifyClone.Shared.Kernel.IDs;

namespace SpotifyClone.Catalog.Application.Features.Tracks.Queries.ListSimilar;

internal sealed class ListSimilarTracksQueryHandler(
    ITrackReadService trackReadService)
    : IQueryHandler<ListSimilarTracksQuery, SimilarTrackList>
{
    private readonly ITrackReadService _trackReadService = trackReadService;

    public async Task<Result<SimilarTrackList>> Handle(
        ListSimilarTracksQuery request,
        CancellationToken cancellationToken)
    {
        var trackId = TrackId.From(request.TrackId);
        if (!await _trackReadService.ExistsAsync(trackId, cancellationToken))
        {
            return Result.Failure<SimilarTrackList>(TrackErrors.NotFound);
        }

        return new SimilarTrackList(
            await _trackReadService.ListSimilarAsync(trackId, request.Limit, cancellationToken));
    }
}
