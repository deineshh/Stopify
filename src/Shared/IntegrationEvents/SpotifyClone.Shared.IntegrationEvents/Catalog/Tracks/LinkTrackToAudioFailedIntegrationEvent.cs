using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Primitives;
using SpotifyClone.Shared.BuildingBlocks.Application.Errors;

namespace SpotifyClone.Shared.IntegrationEvents.Catalog.Tracks;

/// <summary>Catalog could not attach an audio asset to its track; <paramref name="Errors"/> say why.</summary>
public sealed record LinkTrackToAudioFailedIntegrationEvent(
    Guid AudioId,
    IReadOnlyList<Error> Errors)
    : IntegrationEvent;
