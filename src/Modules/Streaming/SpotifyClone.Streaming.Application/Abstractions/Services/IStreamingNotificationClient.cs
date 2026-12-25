using SpotifyClone.Shared.Kernel.IDs;
using SpotifyClone.Streaming.Application.Abstractions.Services.Models;
using SpotifyClone.Streaming.Domain.ValueObjects;

namespace SpotifyClone.Streaming.Application.Abstractions.Services;

public interface IStreamingNotificationClient
{
    Task SendStopPlaybackSignalAsync(
        UserId userId,
        DeviceId deviceId,
        CancellationToken cancellationToken = default);

    /// <summary>The session was moved to the device from another one: it should go on playing.</summary>
    Task SendStartPlaybackSignalAsync(
        UserId userId,
        DeviceId deviceId,
        CancellationToken cancellationToken = default);

    /// <summary>Another device of the user controls this one.</summary>
    Task SendPlaybackControlAsync(
        UserId userId,
        DeviceId deviceId,
        PlaybackControl control,
        CancellationToken cancellationToken = default);

    /// <summary>What plays (or the queue) has changed. The device that did it knows already.</summary>
    Task SendPlaybackChangedSignalAsync(
        UserId userId,
        DeviceId? exceptDeviceId,
        CancellationToken cancellationToken = default);

    /// <summary>The user has logged out of all their devices.</summary>
    Task SendLogoutSignalAsync(
        UserId userId,
        CancellationToken cancellationToken = default);

    /// <summary>One of the user's devices came or went, plays now or got louder.</summary>
    Task SendDevicesChangedSignalAsync(
        UserId userId,
        CancellationToken cancellationToken = default);
}
