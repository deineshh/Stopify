namespace SpotifyClone.Streaming.Application.Features.Playback.Queries;

public sealed record UserActivityList(
    IReadOnlyList<UserActivitySummary> Activities);
