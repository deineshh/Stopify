using SpotifyClone.Catalog.Application.Abstractions.Data;
using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Queries;
using SpotifyClone.Shared.BuildingBlocks.Application.Pagination;
using SpotifyClone.Shared.BuildingBlocks.Application.Results;

namespace SpotifyClone.Catalog.Application.Features.Albums.Queries.ListNewReleases;

internal sealed class ListNewReleasesQueryHandler(
    IAlbumReadService albumReadService)
    : IQueryHandler<ListNewReleasesQuery, AlbumList>
{
    /// <summary>How long a release counts as new.</summary>
    private static readonly TimeSpan _newFor = TimeSpan.FromDays(90);

    private readonly IAlbumReadService _albumReadService = albumReadService;

    public async Task<Result<AlbumList>> Handle(
        ListNewReleasesQuery request,
        CancellationToken cancellationToken)
    {
        if (request.ArtistIds.Count == 0)
        {
            return new AlbumList(new PagedList<AlbumSummary>(
                [], 0, request.Pagination.Page, request.Pagination.PageSize));
        }

        PagedList<AlbumSummary> albums = await _albumReadService.ListReleasedSinceAsync(
            request.ArtistIds,
            DateTimeOffset.UtcNow - _newFor,
            request.Pagination,
            cancellationToken);

        return new AlbumList(albums);
    }
}
