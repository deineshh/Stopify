using MediatR;
using SpotifyClone.Catalog.Application.Abstractions;
using SpotifyClone.Catalog.Domain.Aggregates.Lyrics;
using SpotifyClone.Catalog.Domain.Aggregates.Tracks.Events;
using SpotifyClone.Shared.BuildingBlocks.Application.Outbox;
using SpotifyClone.Shared.IntegrationEvents.Catalog.Tracks;

namespace SpotifyClone.Catalog.Application.EventHandlers.Tracks;

internal sealed class TrackTitleCorrectedDomainEventHandler(
    ICatalogUnitOfWork unit)
    : INotificationHandler<TrackTitleCorrectedDomainEvent>
{
    private readonly ICatalogUnitOfWork _unit = unit;

    public async Task Handle(
        TrackTitleCorrectedDomainEvent notification,
        CancellationToken cancellationToken)
    {
        var integrationEvent = new TrackTitleChangedIntegrationEvent(
                notification.Id.Value,
                notification.Title);

        var message = OutboxMessage.FromIntegrationEvent(integrationEvent);

        await _unit.OutboxMessages.AddAsync(message, cancellationToken);

        // Its lyrics may be known under the new title.
        LyricsSearch? search = await _unit.LyricsSearches.GetByTrackIdAsync(notification.Id, cancellationToken);
        search?.Restart();

        await _unit.CommitAsync(cancellationToken);
    }
}
