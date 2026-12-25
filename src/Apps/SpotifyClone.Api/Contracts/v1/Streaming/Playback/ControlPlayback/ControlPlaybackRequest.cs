using SpotifyClone.Streaming.Application.Abstractions.Services.Models;

namespace SpotifyClone.Api.Contracts.v1.Streaming.Playback.ControlPlayback;

public sealed record ControlPlaybackRequest
{
    /// <summary>The device asking.</summary>
    public required Guid DeviceId { get; init; }

    /// <summary>"play", "resume", "pause", "next", "previous", "seek", "shuffle", "repeat" or "volume".</summary>
    public required string Action { get; init; }

    /// <summary>Seek: the position in milliseconds. Volume: 0–100.</summary>
    public int? Value { get; init; }

    /// <summary>Next: a track further down the queue, instead of the next one.</summary>
    public Guid? TrackId { get; init; }

    /// <summary>Play: what to play.</summary>
    public PlaybackControlTarget? Target { get; init; }
}
