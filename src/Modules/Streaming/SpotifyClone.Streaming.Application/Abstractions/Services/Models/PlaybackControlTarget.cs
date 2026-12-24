namespace SpotifyClone.Streaming.Application.Abstractions.Services.Models;

/// <summary>The same as what a device sends to start a playback itself.</summary>
public sealed record PlaybackControlTarget(
    string ContextType,
    Guid? ContextExternalId,
    Guid? StartTrackId,
    IReadOnlyList<Guid>? TrackIds);
