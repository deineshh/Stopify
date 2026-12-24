using SpotifyClone.Library.Application.Features.SavedPlaylists.Queries;
using SpotifyClone.Shared.BuildingBlocks.Application.Pagination;
using SpotifyClone.Shared.Kernel.IDs;

namespace SpotifyClone.Library.Application.Abstractions.Data;

public interface ISavedPlaylistReadService
{
    /// <summary>The user's saved playlists, the last saved first.</summary>
    Task<PagedList<SavedPlaylistSummary>> ListAsync(
        UserId userId,
        PaginationParams pagination,
        CancellationToken cancellationToken = default);
}
