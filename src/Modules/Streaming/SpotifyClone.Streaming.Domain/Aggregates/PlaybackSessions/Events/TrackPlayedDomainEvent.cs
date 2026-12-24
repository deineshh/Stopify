using SpotifyClone.Shared.BuildingBlocks.Domain.Primitives;
using SpotifyClone.Shared.Kernel.IDs;
using SpotifyClone.Streaming.Domain.ValueObjects;

namespace SpotifyClone.Streaming.Domain.Aggregates.PlaybackSessions.Events;

/// <summary>A track was listened to for long enough to count as played.</summary>
public sealed record TrackPlayedDomainEvent(
    UserId UserId,
    TrackId TrackId,
    PlaybackContext Context,
    DateTimeOffset PlayedAtUtc)
    : DomainEvent;
