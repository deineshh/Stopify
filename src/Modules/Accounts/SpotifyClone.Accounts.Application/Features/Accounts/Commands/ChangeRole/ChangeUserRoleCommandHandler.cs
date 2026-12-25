using SpotifyClone.Accounts.Application.Abstractions.Services;
using SpotifyClone.Accounts.Application.Errors;
using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Commands;
using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Primitives;
using SpotifyClone.Shared.BuildingBlocks.Application.Results;

namespace SpotifyClone.Accounts.Application.Features.Accounts.Commands.ChangeRole;

/// <summary>
/// The user has the new role from their next access token on, so within minutes. What a creator
/// made stays when they become a listener.
/// </summary>
internal sealed class ChangeUserRoleCommandHandler(
    IIdentityService identity,
    ICurrentUser currentUser)
    : ICommandHandler<ChangeUserRoleCommand, ChangeUserRoleCommandResult>
{
    private readonly IIdentityService _identity = identity;
    private readonly ICurrentUser _currentUser = currentUser;

    public async Task<Result<ChangeUserRoleCommandResult>> Handle(
        ChangeUserRoleCommand request,
        CancellationToken cancellationToken)
    {
        // So there is always an admin left.
        if (request.UserId == _currentUser.Id)
        {
            return Result.Failure<ChangeUserRoleCommandResult>(IdentityUserErrors.CannotChangeOwnRole);
        }

        Result changeResult = await _identity.ChangeUserRoleAsync(request.UserId, request.Role);
        if (changeResult.IsFailure)
        {
            return Result.Failure<ChangeUserRoleCommandResult>(changeResult.Errors);
        }

        return new ChangeUserRoleCommandResult();
    }
}
