namespace SpotifyClone.Streaming.Application.Abstractions.Services.Models;

/// <summary>What one of the user's devices tells the one that's playing to do.</summary>
/// <param name="Action">One of <see cref="PlaybackControlActions"/>.</param>
/// <param name="Value">Seek: the position in milliseconds. Volume: 0–100.</param>
/// <param name="TrackId">Next: a track further down the queue, instead of the next one.</param>
/// <param name="Target">Play: what to play.</param>
public sealed record PlaybackControl(
    string Action,
    int? Value,
    Guid? TrackId,
    PlaybackControlTarget? Target);
