using SpotifyClone.Library.Application.Abstractions;
using SpotifyClone.Library.Application.Errors;
using SpotifyClone.Library.Domain.Aggregates.FollowedUsers;
using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Commands;
using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Primitives;
using SpotifyClone.Shared.BuildingBlocks.Application.Results;
using SpotifyClone.Shared.Kernel.IDs;

namespace SpotifyClone.Library.Application.Features.FollowedUsers.Commands.Unfollow;

/// <summary>Unfollowing a user who isn't followed succeeds: either way they aren't now.</summary>
internal sealed class UnfollowUserCommandHandler(
    ILibraryUnitOfWork unit,
    ICurrentUser currentUser)
    : ICommandHandler<UnfollowUserCommand, UnfollowUserCommandResult>
{
    private readonly ILibraryUnitOfWork _unit = unit;
    private readonly ICurrentUser _currentUser = currentUser;

    public async Task<Result<UnfollowUserCommandResult>> Handle(
        UnfollowUserCommand request,
        CancellationToken cancellationToken)
    {
        if (!_currentUser.IsAuthenticated)
        {
            return Result.Failure<UnfollowUserCommandResult>(LibraryErrors.NotLoggedIn);
        }

        FollowedUser? followedUser = await _unit.FollowedUsers.GetAsync(
            UserId.From(_currentUser.Id), UserId.From(request.UserId), cancellationToken);
        if (followedUser is not null)
        {
            await _unit.FollowedUsers.DeleteAsync(followedUser, cancellationToken);
        }

        return new UnfollowUserCommandResult();
    }
}
