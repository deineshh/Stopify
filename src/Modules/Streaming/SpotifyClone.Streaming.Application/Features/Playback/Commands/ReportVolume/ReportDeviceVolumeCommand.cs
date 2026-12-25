using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Commands;

namespace SpotifyClone.Streaming.Application.Features.Playback.Commands.ReportVolume;

/// <summary>A device of the current User says how loud it is, so the others can show it.</summary>
public sealed record ReportDeviceVolumeCommand(
    Guid DeviceId,
    int Volume)
    : ICommand<ReportDeviceVolumeCommandResult>;
