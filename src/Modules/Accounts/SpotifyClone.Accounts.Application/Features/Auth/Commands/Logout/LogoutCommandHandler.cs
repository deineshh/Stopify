using SpotifyClone.Accounts.Application.Abstractions;
using SpotifyClone.Accounts.Application.Abstractions.Services;
using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Commands;
using SpotifyClone.Shared.BuildingBlocks.Application.Results;

namespace SpotifyClone.Accounts.Application.Features.Auth.Commands.Logout;

internal sealed class LogoutCommandHandler(
    IAccountsUnitOfWork unitOfWork,
    ITokenHasher tokenHasher)
    : ICommandHandler<LogoutCommand>
{
    private readonly IAccountsUnitOfWork _unit = unitOfWork;
    private readonly ITokenHasher _tokenHasher = tokenHasher;

    public async Task<Result> Handle(
        LogoutCommand request,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrEmpty(request.RawRefreshToken))
        {
            return Result.Success();
        }

        return await _unit.RefreshTokens.RevokeAsync(
            _tokenHasher.Hash(request.RawRefreshToken),
            replacedByTokenHash: null,
            cancellationToken);
    }
}
