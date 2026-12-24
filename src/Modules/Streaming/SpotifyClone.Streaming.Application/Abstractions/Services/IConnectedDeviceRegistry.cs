using SpotifyClone.Shared.Kernel.IDs;
using SpotifyClone.Streaming.Application.Abstractions.Services.Models;

namespace SpotifyClone.Streaming.Application.Abstractions.Services;

public interface IConnectedDeviceRegistry
{
    /// <summary>The user's devices that are online, each once, the first connected first.</summary>
    IReadOnlyList<ConnectedDevice> GetAllByUserId(UserId userId);
}
