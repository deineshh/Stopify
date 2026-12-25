namespace SpotifyClone.Api.Contracts.v1.Streaming.Playback.RecordOfflinePlays;

public sealed record OfflinePlayRequest
{
    /// <summary>Given by the device, so a play it reports twice counts once.</summary>
    public required Guid Id { get; init; }
    public required Guid TrackId { get; init; }
    public required string ContextType { get; init; }
    public required Guid? ContextExternalId { get; init; }
    public required DateTimeOffset PlayedAtUtc { get; init; }
}
