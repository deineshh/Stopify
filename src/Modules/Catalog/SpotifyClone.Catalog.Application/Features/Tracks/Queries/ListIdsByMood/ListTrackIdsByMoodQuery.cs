using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Queries;

namespace SpotifyClone.Catalog.Application.Features.Tracks.Queries.ListIdsByMood;

/// <summary>All the published Tracks of a Mood, the last released first.</summary>
public sealed record ListTrackIdsByMoodQuery(
    Guid MoodId)
    : IQuery<TrackIdList>;
