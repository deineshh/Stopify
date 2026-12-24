namespace SpotifyClone.Api.Contracts.v1.Streaming.Playback.TransferPlayback;

public sealed record TransferPlaybackResponse(
    string HlsUrl,
    string? DashUrl,
    int StartPositionMs,
    Guid TrackId);
