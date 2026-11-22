using MediatR;
using SpotifyClone.Catalog.Application.Features.Artists.Queries;
using SpotifyClone.Catalog.Application.Features.Artists.Queries.List;
using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Queries;
using SpotifyClone.Shared.BuildingBlocks.Application.Pagination;
using SpotifyClone.Shared.BuildingBlocks.Application.Results;
using SpotifyClone.Shared.ModuleRequests.Catalog.Artists;

namespace SpotifyClone.Catalog.Application.ModuleRequests.Artists;

internal sealed class FindArtistsModuleRequestHandler(
    ISender sender)
    : IQueryHandler<FindArtistsModuleRequest, IReadOnlyList<CatalogArtistModuleDto>>
{
    private readonly ISender _sender = sender;

    public async Task<Result<IReadOnlyList<CatalogArtistModuleDto>>> Handle(
        FindArtistsModuleRequest request,
        CancellationToken cancellationToken)
    {
        Result<ArtistList> result = await _sender.Send(
            new ListArtistsQuery(
                new ArtistFilterParams(Name: request.NamePattern),
                new PaginationParams { PageSize = request.Limit }),
            cancellationToken);
        if (result.IsFailure)
        {
            return Result.Failure<IReadOnlyList<CatalogArtistModuleDto>>(result.Errors);
        }

        IReadOnlyList<CatalogArtistModuleDto> artists = [.. result.Value.Artists.Items
            .Select(a => new CatalogArtistModuleDto(a.Id, a.Name, a.OwnerId))];

        return Result.Success(artists);
    }
}
