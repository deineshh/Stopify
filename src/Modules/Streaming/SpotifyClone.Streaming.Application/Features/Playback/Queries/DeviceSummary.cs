namespace SpotifyClone.Streaming.Application.Features.Playback.Queries;

/// <param name="IsActive">The playback session is on this device.</param>
public sealed record DeviceSummary(
    Guid Id,
    string Name,
    string Type,
    bool IsActive);
