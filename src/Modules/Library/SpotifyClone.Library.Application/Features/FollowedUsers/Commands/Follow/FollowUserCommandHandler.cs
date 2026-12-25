using SpotifyClone.Library.Application.Abstractions;
using SpotifyClone.Library.Application.Errors;
using SpotifyClone.Library.Domain.Aggregates.FollowedUsers;
using SpotifyClone.Library.Domain.Aggregates.FollowedUsers.ValueObjects;
using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Commands;
using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Primitives;
using SpotifyClone.Shared.BuildingBlocks.Application.Results;
using SpotifyClone.Shared.Kernel.IDs;

namespace SpotifyClone.Library.Application.Features.FollowedUsers.Commands.Follow;

/// <summary>Following a user who is already followed succeeds and keeps the original date.</summary>
internal sealed class FollowUserCommandHandler(
    ILibraryUnitOfWork unit,
    ICurrentUser currentUser)
    : ICommandHandler<FollowUserCommand, FollowUserCommandResult>
{
    private readonly ILibraryUnitOfWork _unit = unit;
    private readonly ICurrentUser _currentUser = currentUser;

    public async Task<Result<FollowUserCommandResult>> Handle(
        FollowUserCommand request,
        CancellationToken cancellationToken)
    {
        if (!_currentUser.IsAuthenticated)
        {
            return Result.Failure<FollowUserCommandResult>(LibraryErrors.NotLoggedIn);
        }

        if (request.UserId == _currentUser.Id)
        {
            return Result.Failure<FollowUserCommandResult>(LibraryErrors.CannotFollowYourself);
        }

        var userId = UserId.From(_currentUser.Id);
        var targetUserId = UserId.From(request.UserId);

        FollowedUser? followedUser = await _unit.FollowedUsers.GetAsync(
            userId, targetUserId, cancellationToken);
        if (followedUser is null)
        {
            await _unit.FollowedUsers.AddAsync(
                FollowedUser.Create(FollowedUserId.New(), userId, targetUserId),
                cancellationToken);
        }

        return new FollowUserCommandResult();
    }
}
