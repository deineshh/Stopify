using SpotifyClone.Catalog.Application.Abstractions.Data;
using SpotifyClone.Catalog.Application.Features.Albums.Queries;
using SpotifyClone.Catalog.Domain.Aggregates.Albums.Enums;
using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Queries;
using SpotifyClone.Shared.BuildingBlocks.Application.Results;
using SpotifyClone.Shared.Kernel.Contracts.Catalog;
using SpotifyClone.Shared.ModuleRequests.Catalog.Albums;

namespace SpotifyClone.Catalog.Application.ModuleRequests.Albums;

internal sealed class ListAllAlbumsModuleRequestHandler(
    IAlbumReadService albumReadService)
    : IQueryHandler<ListAllAlbumsModuleRequest, IReadOnlyList<AlbumSharedDto>>
{
    private readonly IAlbumReadService _albumReadService = albumReadService;

    public async Task<Result<IReadOnlyList<AlbumSharedDto>>> Handle(
        ListAllAlbumsModuleRequest request,
        CancellationToken cancellationToken)
    {
        IEnumerable<AlbumSummary> albums = await _albumReadService.GetAllAsync(cancellationToken);

        return Result.Success<IReadOnlyList<AlbumSharedDto>>([.. albums
            .Select(a => new AlbumSharedDto(
                a.Id,
                a.Title,
                a.ReleaseDateUtc,
                a.Type,
                a.Status == AlbumStatus.Published.Value,
                a.Cover?.ImageId,
                a.MainArtists.Select(ma => ma.Id)))]);
    }
}
