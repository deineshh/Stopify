using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Commands;
using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Primitives;
using SpotifyClone.Shared.BuildingBlocks.Application.Results;
using SpotifyClone.Shared.Kernel.IDs;
using SpotifyClone.Streaming.Application.Abstractions.Services;
using SpotifyClone.Streaming.Application.Errors;
using SpotifyClone.Streaming.Domain.ValueObjects;

namespace SpotifyClone.Streaming.Application.Features.Playback.Commands.ReportVolume;

internal sealed class ReportDeviceVolumeCommandHandler(
    IConnectedDeviceRegistry connectedDevices,
    IStreamingNotificationClient notificationClient,
    ICurrentUser currentUser)
    : ICommandHandler<ReportDeviceVolumeCommand, ReportDeviceVolumeCommandResult>
{
    private readonly IConnectedDeviceRegistry _connectedDevices = connectedDevices;
    private readonly IStreamingNotificationClient _notificationClient = notificationClient;
    private readonly ICurrentUser _currentUser = currentUser;

    public async Task<Result<ReportDeviceVolumeCommandResult>> Handle(
        ReportDeviceVolumeCommand request,
        CancellationToken cancellationToken)
    {
        if (!_currentUser.IsAuthenticated)
        {
            return Result.Failure<ReportDeviceVolumeCommandResult>(PlaybackErrors.NotLoggedIn);
        }

        var userId = UserId.From(_currentUser.Id);
        if (_connectedDevices.SetVolume(userId, DeviceId.From(request.DeviceId), request.Volume))
        {
            await _notificationClient.SendDevicesChangedSignalAsync(userId, cancellationToken);
        }

        return new ReportDeviceVolumeCommandResult();
    }
}
