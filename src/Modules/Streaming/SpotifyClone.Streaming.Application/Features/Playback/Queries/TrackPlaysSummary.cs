namespace SpotifyClone.Streaming.Application.Features.Playback.Queries;

/// <summary>How often a Track was played, by everyone or by one User: lately and since the beginning.</summary>
public sealed record TrackPlaysSummary(
    Guid TrackId,
    int RecentPlays,
    int TotalPlays);
