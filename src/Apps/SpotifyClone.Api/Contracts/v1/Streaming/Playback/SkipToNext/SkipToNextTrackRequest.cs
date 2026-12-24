namespace SpotifyClone.Api.Contracts.v1.Streaming.Playback.SkipToNext;

public sealed record SkipToNextTrackRequest
{
    public required Guid DeviceId { get; init; }

    /// <summary>Jumps ahead to this track in the queue, skipping the ones before it.</summary>
    public Guid? TrackId { get; init; }
}
