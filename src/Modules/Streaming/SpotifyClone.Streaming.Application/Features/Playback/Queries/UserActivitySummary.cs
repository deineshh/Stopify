namespace SpotifyClone.Streaming.Application.Features.Playback.Queries;

/// <summary>What a User plays right now, or has played last.</summary>
public sealed record UserActivitySummary(
    Guid UserId,
    Guid TrackId,
    DateTimeOffset PlayedAtUtc,
    bool IsPlaying);
