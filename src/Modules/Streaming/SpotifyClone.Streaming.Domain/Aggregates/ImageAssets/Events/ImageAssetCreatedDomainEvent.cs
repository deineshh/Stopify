using SpotifyClone.Shared.BuildingBlocks.Domain.Primitives;
using SpotifyClone.Shared.Kernel.IDs;

namespace SpotifyClone.Streaming.Domain.Aggregates.ImageAssets.Events;

public sealed record ImageAssetCreatedDomainEvent(
    ImageId ImageId)
    : DomainEvent;
