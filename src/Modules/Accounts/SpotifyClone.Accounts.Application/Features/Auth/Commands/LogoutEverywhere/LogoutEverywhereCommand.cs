using SpotifyClone.Accounts.Application.Abstractions;

namespace SpotifyClone.Accounts.Application.Features.Auth.Commands.LogoutEverywhere;

/// <summary>Logs the current user out of every device, this one too.</summary>
public sealed record LogoutEverywhereCommand
    : IAccountsPersistentCommand;
