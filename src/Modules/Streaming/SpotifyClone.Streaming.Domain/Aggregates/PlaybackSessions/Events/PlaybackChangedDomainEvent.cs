using SpotifyClone.Shared.BuildingBlocks.Domain.Primitives;
using SpotifyClone.Shared.Kernel.IDs;
using SpotifyClone.Streaming.Domain.ValueObjects;

namespace SpotifyClone.Streaming.Domain.Aggregates.PlaybackSessions.Events;

/// <summary>Something plays, stops or plays differently now, other than just going on.</summary>
/// <param name="UserId">Whose session it is.</param>
/// <param name="DeviceId">Where it plays; that device knows already.</param>
public sealed record PlaybackChangedDomainEvent(
    UserId UserId,
    DeviceId DeviceId)
    : DomainEvent;
