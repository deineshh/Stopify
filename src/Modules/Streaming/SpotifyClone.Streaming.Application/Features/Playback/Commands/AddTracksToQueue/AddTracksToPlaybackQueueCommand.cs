using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Commands;

namespace SpotifyClone.Streaming.Application.Features.Playback.Commands.AddTracksToQueue;

/// <summary>Adds the Tracks of an Album or a Playlist to the queue, in order. Ones that are in it already stay where they are.</summary>
public sealed record AddTracksToPlaybackQueueCommand(
    IReadOnlyList<Guid> TrackIds)
    : ICommand<AddTracksToPlaybackQueueCommandResult>;
