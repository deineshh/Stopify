using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Queries;
using SpotifyClone.Shared.BuildingBlocks.Application.Pagination;

namespace SpotifyClone.Library.Application.Features.FollowedUsers.Queries.ListFollowed;

/// <summary>Who a user follows. Everyone can see that, like on their profile.</summary>
public sealed record ListFollowedUsersQuery(
    Guid UserId,
    PaginationParams Pagination)
    : IQuery<FollowedUserList>;
