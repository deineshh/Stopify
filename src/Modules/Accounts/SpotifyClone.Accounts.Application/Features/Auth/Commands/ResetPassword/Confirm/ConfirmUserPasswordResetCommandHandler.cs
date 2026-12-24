using SpotifyClone.Accounts.Application.Abstractions;
using SpotifyClone.Accounts.Application.Abstractions.Services;
using SpotifyClone.Accounts.Application.Models;
using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Commands;
using SpotifyClone.Shared.BuildingBlocks.Application.Results;

namespace SpotifyClone.Accounts.Application.Features.Auth.Commands.ResetPassword.Confirm;

internal sealed class ConfirmUserPasswordResetCommandHandler(
    IAccountsUnitOfWork unit,
    IIdentityService identity,
    IAccountVerificationService verificationService)
    : ICommandHandler<ConfirmUserPasswordResetCommand, ConfirmUserPasswordResetCommandResult>
{
    private readonly IAccountsUnitOfWork _unit = unit;
    private readonly IIdentityService _identity = identity;
    private readonly IAccountVerificationService _verificationService = verificationService;

    public async Task<Result<ConfirmUserPasswordResetCommandResult>> Handle(
        ConfirmUserPasswordResetCommand request,
        CancellationToken cancellationToken)
    {
        Result verificationResult = await _verificationService.ConfirmPasswordResetAsync(
            request.Email, request.Code, request.NewPassword, cancellationToken);
        if (verificationResult.IsFailure)
        {
            return Result.Failure<ConfirmUserPasswordResetCommandResult>(verificationResult.Errors);
        }

        // Whoever knew the old password is logged out everywhere.
        IdentityUserInfo? user = await _identity.FindByEmailAsync(request.Email, cancellationToken);
        if (user is not null)
        {
            Result revokeResult = await _unit.RefreshTokens.RevokeAllAsync(
                user.Id, replacedByTokenHash: null, cancellationToken);
            if (revokeResult.IsFailure)
            {
                return Result.Failure<ConfirmUserPasswordResetCommandResult>(revokeResult.Errors);
            }
        }

        return new ConfirmUserPasswordResetCommandResult();
    }
}
