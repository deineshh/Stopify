namespace SpotifyClone.Api.Contracts.v1.Streaming.Playback.ReportVolume;

public sealed record ReportDeviceVolumeRequest
{
    public required Guid DeviceId { get; init; }

    /// <summary>0–100.</summary>
    public required int Volume { get; init; }
}
