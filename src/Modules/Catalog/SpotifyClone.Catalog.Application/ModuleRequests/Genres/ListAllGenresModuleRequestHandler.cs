using SpotifyClone.Catalog.Application.Abstractions.Data;
using SpotifyClone.Catalog.Application.Features.Genres.Queries;
using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Queries;
using SpotifyClone.Shared.BuildingBlocks.Application.Results;
using SpotifyClone.Shared.Kernel.Contracts.Catalog;
using SpotifyClone.Shared.ModuleRequests.Catalog.Genres;

namespace SpotifyClone.Catalog.Application.ModuleRequests.Genres;

internal sealed class ListAllGenresModuleRequestHandler(
    IGenreReadService genreReadService)
    : IQueryHandler<ListAllGenresModuleRequest, IReadOnlyList<GenreSharedDto>>
{
    private readonly IGenreReadService _genreReadService = genreReadService;

    public async Task<Result<IReadOnlyList<GenreSharedDto>>> Handle(
        ListAllGenresModuleRequest request,
        CancellationToken cancellationToken)
    {
        IEnumerable<GenreSummary> genres = await _genreReadService.GetAllAsync(cancellationToken);

        return Result.Success<IReadOnlyList<GenreSharedDto>>([.. genres
            .Select(g => new GenreSharedDto(g.Id, g.Name, g.CoverImageId))]);
    }
}
