using System.Diagnostics.CodeAnalysis;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.SignalR;
using SpotifyClone.Shared.Kernel.IDs;
using SpotifyClone.Streaming.Application.Abstractions.Services.Models;

namespace SpotifyClone.Streaming.Infrastructure.Notifications;

/// <summary>
/// A player connects as <c>?deviceId=…&amp;deviceName=…&amp;deviceType=…</c>. While it's connected, the
/// user's other devices can move the playback to it.
/// </summary>
public sealed class StreamingHub(
    ConnectedDeviceRegistry connectedDevices)
    : Hub
{
    private const int MaxDeviceNameLength = 50;
    private const string DefaultDeviceName = "Web browser";
    private const string DefaultDeviceType = "computer";
    private static readonly string[] _deviceTypes = [DefaultDeviceType, "smartphone", "tablet"];

    private readonly ConnectedDeviceRegistry _connectedDevices = connectedDevices;

    public override async Task OnConnectedAsync()
    {
        string? userId = Context.UserIdentifier;
        string? deviceId = Context.GetHttpContext()?.Request.Query["deviceId"];

        if (!string.IsNullOrWhiteSpace(userId) && !string.IsNullOrWhiteSpace(deviceId))
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, $"{userId}_{deviceId}");
        }

        if (TryGetUserId(out UserId? id) && Guid.TryParse(deviceId, out Guid deviceGuid))
        {
            _connectedDevices.Add(id, Context.ConnectionId, DescribeDevice(deviceGuid));
            await SendDevicesChangedAsync();
        }

        await base.OnConnectedAsync();
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        if (TryGetUserId(out UserId? id))
        {
            _connectedDevices.Remove(id, Context.ConnectionId);
            await SendDevicesChangedAsync();
        }

        await base.OnDisconnectedAsync(exception);
    }

    private bool TryGetUserId([NotNullWhen(true)] out UserId? userId)
    {
        userId = Guid.TryParse(Context.UserIdentifier, out Guid value) ? UserId.From(value) : null;
        return userId is not null;
    }

    private ConnectedDevice DescribeDevice(Guid deviceId)
    {
        IQueryCollection? query = Context.GetHttpContext()?.Request.Query;
        string? name = query?["deviceName"].ToString().Trim();
        string? type = query?["deviceType"];

        return new ConnectedDevice(
            deviceId,
            string.IsNullOrEmpty(name) ? DefaultDeviceName : name[..Math.Min(name.Length, MaxDeviceNameLength)],
            _deviceTypes.Contains(type) ? type! : DefaultDeviceType);
    }

    private Task SendDevicesChangedAsync()
        => Clients
            .User(Context.UserIdentifier!)
            .SendAsync("ReceiveDevicesChanged");
}
