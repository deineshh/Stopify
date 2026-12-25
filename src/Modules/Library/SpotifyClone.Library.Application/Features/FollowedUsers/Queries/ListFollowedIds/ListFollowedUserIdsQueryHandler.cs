using SpotifyClone.Library.Application.Abstractions.Data;
using SpotifyClone.Library.Application.Errors;
using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Primitives;
using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Queries;
using SpotifyClone.Shared.BuildingBlocks.Application.Results;
using SpotifyClone.Shared.Kernel.IDs;

namespace SpotifyClone.Library.Application.Features.FollowedUsers.Queries.ListFollowedIds;

internal sealed class ListFollowedUserIdsQueryHandler(
    IFollowedUserReadService followedUserReadService,
    ICurrentUser currentUser)
    : IQueryHandler<ListFollowedUserIdsQuery, FollowedUserIds>
{
    private readonly IFollowedUserReadService _followedUserReadService = followedUserReadService;
    private readonly ICurrentUser _currentUser = currentUser;

    public async Task<Result<FollowedUserIds>> Handle(
        ListFollowedUserIdsQuery request,
        CancellationToken cancellationToken)
    {
        if (!_currentUser.IsAuthenticated)
        {
            return Result.Failure<FollowedUserIds>(LibraryErrors.NotLoggedIn);
        }

        IReadOnlyList<Guid> userIds = await _followedUserReadService.ListFollowedIdsAsync(
            UserId.From(_currentUser.Id), cancellationToken);

        return new FollowedUserIds(userIds);
    }
}
