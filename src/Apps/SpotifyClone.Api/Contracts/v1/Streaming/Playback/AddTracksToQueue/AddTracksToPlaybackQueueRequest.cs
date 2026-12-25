namespace SpotifyClone.Api.Contracts.v1.Streaming.Playback.AddTracksToQueue;

public sealed record AddTracksToPlaybackQueueRequest
{
    public required IReadOnlyList<Guid> TrackIds { get; init; }
}
