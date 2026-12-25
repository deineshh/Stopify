using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Primitives;

namespace SpotifyClone.Shared.IntegrationEvents.Catalog.Tracks;

/// <param name="ArchivedByUserId">Null when the app did it by itself.</param>
public sealed record TrackArchivedIntegrationEvent(
    Guid Id,
    Guid? ArchivedByUserId = null)
    : IntegrationEvent;
