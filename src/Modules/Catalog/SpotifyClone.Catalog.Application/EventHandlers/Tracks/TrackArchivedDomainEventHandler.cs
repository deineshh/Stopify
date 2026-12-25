using MediatR;
using SpotifyClone.Catalog.Application.Abstractions;
using SpotifyClone.Catalog.Domain.Aggregates.Tracks.Events;
using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Primitives;
using SpotifyClone.Shared.BuildingBlocks.Application.Outbox;
using SpotifyClone.Shared.IntegrationEvents.Catalog.Tracks;

namespace SpotifyClone.Catalog.Application.EventHandlers.Tracks;

internal sealed class TrackArchivedDomainEventHandler(
    ICatalogUnitOfWork unit,
    ICurrentUser currentUser)
    : INotificationHandler<TrackArchivedDomainEvent>
{
    private readonly ICatalogUnitOfWork _unit = unit;
    private readonly ICurrentUser _currentUser = currentUser;

    public async Task Handle(
        TrackArchivedDomainEvent notification,
        CancellationToken cancellationToken)
    {
        var integrationEvent = new TrackArchivedIntegrationEvent(
                notification.Id.Value,
                _currentUser.IsAuthenticated ? _currentUser.Id : null);

        var message = OutboxMessage.FromIntegrationEvent(integrationEvent);

        await _unit.OutboxMessages.AddAsync(message, cancellationToken);
        await _unit.CommitAsync(cancellationToken);
    }
}
