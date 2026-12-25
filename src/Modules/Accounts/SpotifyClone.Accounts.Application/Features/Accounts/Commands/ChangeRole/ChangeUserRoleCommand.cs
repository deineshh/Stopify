using SpotifyClone.Accounts.Application.Abstractions;

namespace SpotifyClone.Accounts.Application.Features.Accounts.Commands.ChangeRole;

public sealed record ChangeUserRoleCommand(
    Guid UserId,
    string Role)
    : IAccountsPersistentCommand<ChangeUserRoleCommandResult>;
