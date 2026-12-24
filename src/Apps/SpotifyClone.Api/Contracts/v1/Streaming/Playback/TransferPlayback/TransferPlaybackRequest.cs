namespace SpotifyClone.Api.Contracts.v1.Streaming.Playback.TransferPlayback;

public sealed record TransferPlaybackRequest
{
    /// <summary>The device asking.</summary>
    public required Guid DeviceId { get; init; }

    /// <summary>The device to play on; can be the one asking.</summary>
    public required Guid TargetDeviceId { get; init; }
}
