using SpotifyClone.Library.Application.Features.FollowedArtists.Queries;
using SpotifyClone.Shared.BuildingBlocks.Application.Pagination;
using SpotifyClone.Shared.Kernel.IDs;

namespace SpotifyClone.Library.Application.Abstractions.Data;

public interface IFollowedArtistReadService
{
    /// <summary>The artists the user follows, the last followed first.</summary>
    Task<PagedList<FollowedArtistSummary>> ListAsync(
        UserId userId,
        PaginationParams pagination,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Guid>> ListIdsAsync(
        UserId userId,
        CancellationToken cancellationToken = default);
}
