namespace SpotifyClone.Streaming.Application.Features.Playback.Queries;

public sealed record DeviceList(
    IReadOnlyList<DeviceSummary> Devices);
