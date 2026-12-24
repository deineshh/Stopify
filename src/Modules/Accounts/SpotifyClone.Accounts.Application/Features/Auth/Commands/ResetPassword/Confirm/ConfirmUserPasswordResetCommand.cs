using SpotifyClone.Accounts.Application.Abstractions;

namespace SpotifyClone.Accounts.Application.Features.Auth.Commands.ResetPassword.Confirm;

public sealed record ConfirmUserPasswordResetCommand(
    string Email,
    string Code,
    string NewPassword)
    : IAccountsPersistentCommand<ConfirmUserPasswordResetCommandResult>;
