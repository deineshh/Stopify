namespace SpotifyClone.Streaming.Application.Features.Playback.Commands.Transfer;

public sealed record TransferPlaybackCommandResult(
    string HlsUrl,
    string? DashUrl,
    int StartPositionMs,
    Guid TrackId);
