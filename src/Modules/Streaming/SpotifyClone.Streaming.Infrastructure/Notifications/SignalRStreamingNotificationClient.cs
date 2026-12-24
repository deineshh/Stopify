using Microsoft.AspNetCore.SignalR;
using SpotifyClone.Shared.Kernel.IDs;
using SpotifyClone.Streaming.Application.Abstractions.Services;
using SpotifyClone.Streaming.Domain.ValueObjects;

namespace SpotifyClone.Streaming.Infrastructure.Notifications;

internal sealed class SignalRStreamingNotificationClient(
    IHubContext<StreamingHub> hubContext,
    ConnectedDeviceRegistry connectedDevices)
    : IStreamingNotificationClient
{
    private readonly IHubContext<StreamingHub> _hubContext = hubContext;
    private readonly ConnectedDeviceRegistry _connectedDevices = connectedDevices;

    /// <summary>The session has moved, so the device lists that are open change too.</summary>
    public async Task SendStopPlaybackSignalAsync(
        UserId userId,
        DeviceId deviceId,
        CancellationToken cancellationToken = default)
    {
        await _hubContext.Clients
            .Group($"{userId.Value}_{deviceId.Value}")
            .SendAsync("ReceiveStopPlayback", cancellationToken);

        await _hubContext.Clients
            .User(userId.Value.ToString())
            .SendAsync("ReceiveDevicesChanged", cancellationToken);
    }

    /// <summary>To one connection only, or a browser would start playing in every tab.</summary>
    public async Task SendStartPlaybackSignalAsync(
        UserId userId,
        DeviceId deviceId,
        CancellationToken cancellationToken = default)
    {
        string? connectionId = _connectedDevices.FindConnectionId(userId, deviceId);
        if (connectionId is not null)
        {
            await _hubContext.Clients
                .Client(connectionId)
                .SendAsync("ReceiveStartPlayback", cancellationToken);
        }
    }
}
