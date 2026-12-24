using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Commands;

namespace SpotifyClone.Streaming.Application.Features.Playback.Commands.SkipToNext;

/// <summary>Plays the next Track, or jumps ahead to <paramref name="TrackId"/> in the queue.</summary>
public sealed record SkipToNextTrackCommand(
    Guid DeviceId,
    Guid? TrackId = null)
    : ICommand<SkipToNextTrackCommandResult>;
