using SpotifyClone.Accounts.Application.Abstractions;
using SpotifyClone.Accounts.Application.Errors;
using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Commands;
using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Primitives;
using SpotifyClone.Shared.BuildingBlocks.Application.Results;
using SpotifyClone.Shared.Kernel.IDs;

namespace SpotifyClone.Accounts.Application.Features.Auth.Commands.LogoutEverywhere;

internal sealed class LogoutEverywhereCommandHandler(
    IAccountsUnitOfWork unit,
    ICurrentUser currentUser)
    : ICommandHandler<LogoutEverywhereCommand>
{
    private readonly IAccountsUnitOfWork _unit = unit;
    private readonly ICurrentUser _currentUser = currentUser;

    public async Task<Result> Handle(
        LogoutEverywhereCommand request,
        CancellationToken cancellationToken)
    {
        if (!_currentUser.IsAuthenticated)
        {
            return Result.Failure(AuthErrors.NotLoggedIn);
        }

        return await _unit.RefreshTokens.RevokeAllAsync(
            UserId.From(_currentUser.Id), replacedByTokenHash: null, cancellationToken);
    }
}
