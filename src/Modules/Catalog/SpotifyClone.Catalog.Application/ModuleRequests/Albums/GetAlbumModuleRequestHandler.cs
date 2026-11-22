using MediatR;
using SpotifyClone.Catalog.Application.Features.Albums.Queries;
using SpotifyClone.Catalog.Application.Features.Albums.Queries.GetDetails;
using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Queries;
using SpotifyClone.Shared.BuildingBlocks.Application.Results;
using SpotifyClone.Shared.ModuleRequests.Catalog.Albums;

namespace SpotifyClone.Catalog.Application.ModuleRequests.Albums;

internal sealed class GetAlbumModuleRequestHandler(
    ISender sender)
    : IQueryHandler<GetAlbumModuleRequest, CatalogAlbumModuleDto>
{
    private readonly ISender _sender = sender;

    public async Task<Result<CatalogAlbumModuleDto>> Handle(
        GetAlbumModuleRequest request,
        CancellationToken cancellationToken)
    {
        Result<AlbumDetails> result = await _sender.Send(
            new GetAlbumDetailsQuery(request.AlbumId),
            cancellationToken);

        return result.IsFailure
            ? Result.Failure<CatalogAlbumModuleDto>(result.Errors)
            : result.Value.ToModuleDto();
    }
}
