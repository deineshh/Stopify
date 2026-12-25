namespace SpotifyClone.Streaming.Application.Features.Playback.Commands.RecordOfflinePlays;

/// <summary>A track that was listened to for long enough to count as played, on a device without a connection.</summary>
/// <param name="Id">Given by the device, so a play it reports twice counts once.</param>
public sealed record OfflinePlay(
    Guid Id,
    Guid TrackId,
    string ContextType,
    Guid? ContextExternalId,
    DateTimeOffset PlayedAtUtc);
