using MediatR;
using SpotifyClone.Catalog.Application.Features.Albums.Queries;
using SpotifyClone.Catalog.Application.Features.Albums.Queries.List;
using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Queries;
using SpotifyClone.Shared.BuildingBlocks.Application.Pagination;
using SpotifyClone.Shared.BuildingBlocks.Application.Results;
using SpotifyClone.Shared.ModuleRequests.Catalog.Albums;

namespace SpotifyClone.Catalog.Application.ModuleRequests.Albums;

internal sealed class FindAlbumsModuleRequestHandler(
    ISender sender)
    : IQueryHandler<FindAlbumsModuleRequest, IReadOnlyList<CatalogAlbumModuleDto>>
{
    private readonly ISender _sender = sender;

    public async Task<Result<IReadOnlyList<CatalogAlbumModuleDto>>> Handle(
        FindAlbumsModuleRequest request,
        CancellationToken cancellationToken)
    {
        // ListAlbumsQuery already limits non-admins to published albums and their own drafts.
        Result<AlbumList> result = await _sender.Send(
            new ListAlbumsQuery(
                new AlbumFilterParams(Title: request.TitlePattern),
                new PaginationParams { PageSize = request.Limit }),
            cancellationToken);
        if (result.IsFailure)
        {
            return Result.Failure<IReadOnlyList<CatalogAlbumModuleDto>>(result.Errors);
        }

        IReadOnlyList<CatalogAlbumModuleDto> albums = [.. result.Value.Albums.Items
            .Select(a => a.ToModuleDto())];

        return Result.Success(albums);
    }
}
