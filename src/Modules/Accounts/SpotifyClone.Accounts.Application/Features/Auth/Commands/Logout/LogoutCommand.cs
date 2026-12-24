using SpotifyClone.Accounts.Application.Abstractions;

namespace SpotifyClone.Accounts.Application.Features.Auth.Commands.Logout;

/// <summary>Logs out of one device: the one with this refresh token (null if it has none any more).</summary>
public sealed record LogoutCommand(
    string? RawRefreshToken)
    : IAccountsPersistentCommand;
