using MediatR;
using SpotifyClone.Catalog.Application.Features.Tracks.Queries;
using SpotifyClone.Catalog.Application.Features.Tracks.Queries.ListSimilar;
using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Queries;
using SpotifyClone.Shared.BuildingBlocks.Application.Results;
using SpotifyClone.Shared.ModuleRequests.Catalog.Tracks;

namespace SpotifyClone.Catalog.Application.ModuleRequests.Tracks;

internal sealed class FindSimilarTracksModuleRequestHandler(
    ISender sender)
    : IQueryHandler<FindSimilarTracksModuleRequest, IReadOnlyList<SimilarTrackModuleDto>>
{
    private readonly ISender _sender = sender;

    public async Task<Result<IReadOnlyList<SimilarTrackModuleDto>>> Handle(
        FindSimilarTracksModuleRequest request,
        CancellationToken cancellationToken)
    {
        Result<SimilarTrackList> result = await _sender.Send(
            new ListSimilarTracksQuery(request.TrackId, request.Limit), cancellationToken);
        if (result.IsFailure)
        {
            return Result.Failure<IReadOnlyList<SimilarTrackModuleDto>>(result.Errors);
        }

        return Result.Success<IReadOnlyList<SimilarTrackModuleDto>>([.. result.Value.Tracks
            .Select(t => new SimilarTrackModuleDto(t.TrackId, t.MainArtistIds, t.Score))]);
    }
}
