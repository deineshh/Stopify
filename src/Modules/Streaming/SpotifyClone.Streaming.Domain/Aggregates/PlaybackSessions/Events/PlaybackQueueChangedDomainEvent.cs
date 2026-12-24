using SpotifyClone.Shared.BuildingBlocks.Domain.Primitives;
using SpotifyClone.Shared.Kernel.IDs;

namespace SpotifyClone.Streaming.Domain.Aggregates.PlaybackSessions.Events;

/// <summary>The user put a track in the queue or took one out, on any of their devices.</summary>
public sealed record PlaybackQueueChangedDomainEvent(
    UserId UserId)
    : DomainEvent;
