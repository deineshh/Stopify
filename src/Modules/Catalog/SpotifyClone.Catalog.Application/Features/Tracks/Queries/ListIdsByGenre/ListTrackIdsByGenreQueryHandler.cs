using SpotifyClone.Catalog.Application.Abstractions.Data;
using SpotifyClone.Catalog.Application.Errors;
using SpotifyClone.Catalog.Domain.Aggregates.Genres.ValueObjects;
using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Queries;
using SpotifyClone.Shared.BuildingBlocks.Application.Results;

namespace SpotifyClone.Catalog.Application.Features.Tracks.Queries.ListIdsByGenre;

internal sealed class ListTrackIdsByGenreQueryHandler(
    IGenreReadService genreReadService,
    ITrackReadService trackReadService)
    : IQueryHandler<ListTrackIdsByGenreQuery, TrackIdList>
{
    private readonly IGenreReadService _genreReadService = genreReadService;
    private readonly ITrackReadService _trackReadService = trackReadService;

    public async Task<Result<TrackIdList>> Handle(
        ListTrackIdsByGenreQuery request,
        CancellationToken cancellationToken)
    {
        var genreId = GenreId.From(request.GenreId);
        if (!await _genreReadService.ExistsAsync(genreId, cancellationToken))
        {
            return Result.Failure<TrackIdList>(GenreErrors.NotFound);
        }

        return new TrackIdList(
            await _trackReadService.GetPublishedIdsByGenreAsync(genreId, cancellationToken));
    }
}
