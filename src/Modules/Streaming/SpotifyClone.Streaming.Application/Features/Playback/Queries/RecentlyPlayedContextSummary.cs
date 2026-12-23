namespace SpotifyClone.Streaming.Application.Features.Playback.Queries;

public sealed record RecentlyPlayedContextSummary(
    string ContextType,
    Guid ContextExternalId,
    DateTimeOffset PlayedAtUtc);
