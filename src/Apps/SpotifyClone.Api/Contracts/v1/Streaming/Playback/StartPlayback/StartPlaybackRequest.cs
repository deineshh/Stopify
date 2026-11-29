namespace SpotifyClone.Api.Contracts.v1.Streaming.Playback.StartPlayback;

public sealed record StartPlaybackRequest
{
    public required Guid DeviceId { get; init; }
    public required string ContextType { get; init; }
    public required Guid? ContextExternalId { get; init; }
    public required Guid? StartTrackId { get; init; }

    /// <summary>
    /// Only for the "search" context: the search results to play, in order. The start track
    /// plays first; without a list only the start track plays.
    /// </summary>
    public IReadOnlyList<Guid>? TrackIds { get; init; }
}
