using SpotifyClone.Accounts.Application.Abstractions;

namespace SpotifyClone.Accounts.Application.Features.Accounts.Commands.EditPrivacy;

public sealed record EditUserPrivacyCommand(
    Guid UserId,
    bool SharesListeningActivity)
    : IAccountsPersistentCommand<EditUserPrivacyCommandResult>;
