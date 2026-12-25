using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Commands;

namespace SpotifyClone.Streaming.Application.Features.Playback.Commands.LogOutDevices;

/// <summary>
/// Tells the current User's devices that are online that they have been logged out. Otherwise
/// they would only notice when their access token expires.
/// </summary>
public sealed record LogOutDevicesCommand
    : ICommand<LogOutDevicesCommandResult>;
