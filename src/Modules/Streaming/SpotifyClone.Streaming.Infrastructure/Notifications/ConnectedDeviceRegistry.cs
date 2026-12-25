using System.Collections.Concurrent;
using System.Collections.Immutable;
using SpotifyClone.Shared.Kernel.IDs;
using SpotifyClone.Streaming.Application.Abstractions.Services;
using SpotifyClone.Streaming.Application.Abstractions.Services.Models;
using SpotifyClone.Streaming.Domain.ValueObjects;

namespace SpotifyClone.Streaming.Infrastructure.Notifications;

/// <summary>
/// The devices connected to <see cref="StreamingHub"/>. Kept in memory, like the hub's connections
/// themselves: after a restart the devices connect again. A browser has one connection per tab.
/// </summary>
public sealed class ConnectedDeviceRegistry : IConnectedDeviceRegistry
{
    private readonly ConcurrentDictionary<UserId, ImmutableList<DeviceConnection>> _connections = new();

    public IReadOnlyList<ConnectedDevice> GetAllByUserId(UserId userId)
        => [.. GetConnections(userId)
            .Select(c => c.Device)
            .DistinctBy(d => d.Id)];

    /// <summary>The device's newest connection (the tab opened last), or null if it isn't online.</summary>
    public string? FindConnectionId(UserId userId, DeviceId deviceId)
        => GetConnections(userId)
            .FindLast(c => c.Device.Id == deviceId.Value)
            ?.ConnectionId;

    public void Add(UserId userId, string connectionId, ConnectedDevice device)
    {
        var connection = new DeviceConnection(connectionId, device);

        _connections.AddOrUpdate(
            userId,
            [connection],
            (_, connections) => connections.Add(connection));
    }

    public void Remove(UserId userId, string connectionId)
    {
        ImmutableList<DeviceConnection> remaining = _connections.AddOrUpdate(
            userId,
            [],
            (_, connections) => connections.RemoveAll(c => c.ConnectionId == connectionId));

        if (remaining.IsEmpty)
        {
            // Only if it's still this empty list: another device can have connected meanwhile.
            _connections.TryRemove(KeyValuePair.Create(userId, remaining));
        }
    }

    public bool SetVolume(UserId userId, DeviceId deviceId, int volume)
    {
        if (GetAllByUserId(userId).FirstOrDefault(d => d.Id == deviceId.Value) is not { } device ||
            device.Volume == volume)
        {
            return false;
        }

        _connections.AddOrUpdate(
            userId,
            [],
            (_, connections) => connections.ConvertAll(c => c.Device.Id == deviceId.Value
                ? c with { Device = c.Device with { Volume = volume } }
                : c));

        return true;
    }

    private ImmutableList<DeviceConnection> GetConnections(UserId userId)
        => _connections.GetValueOrDefault(userId, []);

    private sealed record DeviceConnection(
        string ConnectionId,
        ConnectedDevice Device);
}
