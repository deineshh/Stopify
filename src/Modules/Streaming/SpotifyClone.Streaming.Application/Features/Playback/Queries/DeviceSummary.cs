namespace SpotifyClone.Streaming.Application.Features.Playback.Queries;

/// <param name="IsActive">The playback session is on this device.</param>
/// <param name="Volume">0–100, or null when it can't be changed from a player (iPhones).</param>
public sealed record DeviceSummary(
    Guid Id,
    string Name,
    string Type,
    bool IsActive,
    int? Volume);
