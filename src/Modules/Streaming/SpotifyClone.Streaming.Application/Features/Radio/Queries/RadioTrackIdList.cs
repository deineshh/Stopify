namespace SpotifyClone.Streaming.Application.Features.Radio.Queries;

public sealed record RadioTrackIdList(
    IReadOnlyList<Guid> TrackIds);
