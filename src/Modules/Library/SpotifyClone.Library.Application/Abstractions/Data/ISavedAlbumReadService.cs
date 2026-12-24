using SpotifyClone.Library.Application.Features.SavedAlbums.Queries;
using SpotifyClone.Shared.BuildingBlocks.Application.Pagination;
using SpotifyClone.Shared.Kernel.IDs;

namespace SpotifyClone.Library.Application.Abstractions.Data;

public interface ISavedAlbumReadService
{
    /// <summary>The user's saved albums, the last saved first.</summary>
    Task<PagedList<SavedAlbumSummary>> ListAsync(
        UserId userId,
        PaginationParams pagination,
        CancellationToken cancellationToken = default);
}
