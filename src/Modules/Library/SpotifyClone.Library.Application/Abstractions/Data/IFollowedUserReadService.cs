using SpotifyClone.Library.Application.Features.FollowedUsers.Queries;
using SpotifyClone.Shared.BuildingBlocks.Application.Pagination;
using SpotifyClone.Shared.Kernel.IDs;

namespace SpotifyClone.Library.Application.Abstractions.Data;

public interface IFollowedUserReadService
{
    /// <summary>The users the user follows, the last followed first.</summary>
    Task<PagedList<FollowedUserSummary>> ListFollowedAsync(
        UserId userId,
        PaginationParams pagination,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Guid>> ListFollowedIdsAsync(
        UserId userId,
        CancellationToken cancellationToken = default);

    /// <summary>The users who follow the user, the newest follower first.</summary>
    Task<PagedList<FollowedUserSummary>> ListFollowersAsync(
        UserId userId,
        PaginationParams pagination,
        CancellationToken cancellationToken = default);
}
