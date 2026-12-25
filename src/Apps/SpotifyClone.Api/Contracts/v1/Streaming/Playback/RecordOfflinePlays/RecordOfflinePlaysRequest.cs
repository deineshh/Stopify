namespace SpotifyClone.Api.Contracts.v1.Streaming.Playback.RecordOfflinePlays;

public sealed record RecordOfflinePlaysRequest
{
    public required IReadOnlyList<OfflinePlayRequest> Plays { get; init; }
}
