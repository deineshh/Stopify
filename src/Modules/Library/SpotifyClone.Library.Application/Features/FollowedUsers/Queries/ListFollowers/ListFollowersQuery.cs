using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Queries;
using SpotifyClone.Shared.BuildingBlocks.Application.Pagination;

namespace SpotifyClone.Library.Application.Features.FollowedUsers.Queries.ListFollowers;

/// <summary>Who follows a user. Everyone can see that, like on their profile.</summary>
public sealed record ListFollowersQuery(
    Guid UserId,
    PaginationParams Pagination)
    : IQuery<FollowedUserList>;
