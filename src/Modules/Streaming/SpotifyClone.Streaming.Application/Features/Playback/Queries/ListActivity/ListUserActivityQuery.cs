using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Queries;

namespace SpotifyClone.Streaming.Application.Features.Playback.Queries.ListActivity;

/// <summary>
/// What these users play right now or have played last in the last 30 days: who is listening
/// first, then the last played first. Only ask for users who share their activity.
/// </summary>
public sealed record ListUserActivityQuery(
    IReadOnlyCollection<Guid> UserIds)
    : IQuery<UserActivityList>;
