namespace SpotifyClone.Streaming.Application.Features.Playback.Queries;

public sealed record TrackPlaysList(
    IReadOnlyList<TrackPlaysSummary> Tracks);
