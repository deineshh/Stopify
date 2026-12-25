using SpotifyClone.Shared.Kernel.IDs;
using SpotifyClone.Streaming.Application.Abstractions.Services.Models;
using SpotifyClone.Streaming.Domain.ValueObjects;

namespace SpotifyClone.Streaming.Application.Abstractions.Services;

public interface IConnectedDeviceRegistry
{
    /// <summary>The user's devices that are online, each once, the first connected first.</summary>
    IReadOnlyList<ConnectedDevice> GetAllByUserId(UserId userId);

    /// <summary>Returns false when it was as loud before, or isn't online.</summary>
    bool SetVolume(UserId userId, DeviceId deviceId, int volume);
}
