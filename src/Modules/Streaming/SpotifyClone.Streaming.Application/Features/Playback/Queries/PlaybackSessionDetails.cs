namespace SpotifyClone.Streaming.Application.Features.Playback.Queries;

/// <param name="CurrentPositionMs">Where the Track was when the session changed last.</param>
/// <param name="MsSinceUpdate">
/// How long ago that was. While it plays, the position is this much further by now (a device can't
/// tell from <paramref name="UpdatedAtUtc"/>: its clock may be wrong).
/// </param>
public sealed record PlaybackSessionDetails(
    Guid Id,
    Guid UserId,
    Guid? TrackId,
    Guid DeviceId,
    string ContextType,
    Guid? ContextExternalId,
    int CurrentPositionMs,
    bool IsPlaying,
    bool IsShuffled,
    string RepeatMode,
    DateTimeOffset UpdatedAtUtc,
    int MsSinceUpdate);
