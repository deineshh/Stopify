using SpotifyClone.Shared.BuildingBlocks.Application.Pagination;

namespace SpotifyClone.Library.Application.Features.FollowedUsers.Queries;

public sealed record FollowedUserList(
    PagedList<FollowedUserSummary> Users);
