using Microsoft.AspNetCore.SignalR;
using SpotifyClone.Shared.Kernel.IDs;
using SpotifyClone.Streaming.Application.Abstractions.Services;
using SpotifyClone.Streaming.Application.Abstractions.Services.Models;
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

        await SendDevicesChangedSignalAsync(userId, cancellationToken);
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

    /// <summary>To every tab of a browser: only the one that has the song does something.</summary>
    public Task SendPlaybackControlAsync(
        UserId userId,
        DeviceId deviceId,
        PlaybackControl control,
        CancellationToken cancellationToken = default)
        => _hubContext.Clients
            .Group($"{userId.Value}_{deviceId.Value}")
            .SendAsync("ReceivePlaybackControl", control, cancellationToken);

    public async Task SendPlaybackChangedSignalAsync(
        UserId userId,
        DeviceId? exceptDeviceId,
        CancellationToken cancellationToken = default)
    {
        List<string> groups = [.. _connectedDevices
            .GetAllByUserId(userId)
            .Where(d => d.Id != exceptDeviceId?.Value)
            .Select(d => $"{userId.Value}_{d.Id}")];

        if (groups.Count > 0)
        {
            await _hubContext.Clients
                .Groups(groups)
                .SendAsync("ReceivePlaybackChanged", cancellationToken);
        }
    }

    public Task SendLogoutSignalAsync(
        UserId userId,
        CancellationToken cancellationToken = default)
        => _hubContext.Clients
            .User(userId.Value.ToString())
            .SendAsync("ReceiveLogout", cancellationToken);

    public Task SendDevicesChangedSignalAsync(
        UserId userId,
        CancellationToken cancellationToken = default)
        => _hubContext.Clients
            .User(userId.Value.ToString())
            .SendAsync("ReceiveDevicesChanged", cancellationToken);
}
