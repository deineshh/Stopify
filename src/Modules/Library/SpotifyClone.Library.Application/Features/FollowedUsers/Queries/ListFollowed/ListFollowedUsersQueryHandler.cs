using SpotifyClone.Library.Application.Abstractions.Data;
using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Queries;
using SpotifyClone.Shared.BuildingBlocks.Application.Pagination;
using SpotifyClone.Shared.BuildingBlocks.Application.Results;
using SpotifyClone.Shared.Kernel.IDs;

namespace SpotifyClone.Library.Application.Features.FollowedUsers.Queries.ListFollowed;

internal sealed class ListFollowedUsersQueryHandler(
    IFollowedUserReadService followedUserReadService)
    : IQueryHandler<ListFollowedUsersQuery, FollowedUserList>
{
    private readonly IFollowedUserReadService _followedUserReadService = followedUserReadService;

    public async Task<Result<FollowedUserList>> Handle(
        ListFollowedUsersQuery request,
        CancellationToken cancellationToken)
    {
        PagedList<FollowedUserSummary> users = await _followedUserReadService.ListFollowedAsync(
            UserId.From(request.UserId), request.Pagination, cancellationToken);

        return new FollowedUserList(users);
    }
}
