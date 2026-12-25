using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Commands;
using SpotifyClone.Streaming.Application.Abstractions.Services.Models;

namespace SpotifyClone.Streaming.Application.Features.Playback.Commands.Control;

/// <summary>
/// Remote control: passes on what the current User does on one device to the one that's playing.
/// That one does it and changes the session itself, like when it's used directly.
/// </summary>
public sealed record ControlPlaybackCommand(
    Guid DeviceId,
    PlaybackControl Control)
    : ICommand<ControlPlaybackCommandResult>;
