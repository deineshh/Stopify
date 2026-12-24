using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Commands;

namespace SpotifyClone.Streaming.Application.Features.Playback.Commands.Transfer;

/// <summary>Goes on playing on another device (or on this one), from the same position.</summary>
/// <param name="DeviceId">The device asking.</param>
/// <param name="TargetDeviceId">The device to play on.</param>
public sealed record TransferPlaybackCommand(
    Guid DeviceId,
    Guid TargetDeviceId)
    : ICommand<TransferPlaybackCommandResult>;
