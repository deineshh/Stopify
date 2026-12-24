using MediatR;
using SpotifyClone.Accounts.Application.Abstractions;
using SpotifyClone.Accounts.Domain.Aggregates.Users.Events;
using SpotifyClone.Shared.BuildingBlocks.Application.Outbox;
using SpotifyClone.Shared.IntegrationEvents.Accounts.Users;
using SpotifyClone.Shared.IntegrationEvents.Catalog.Albums;

namespace SpotifyClone.Accounts.Application.EventHandlers.Users;

internal sealed class UserProfileUnlinkedFromAvatarImageDomainEventHandler(
    IAccountsUnitOfWork unit)
    : INotificationHandler<UserProfileUnlinkedFromAvatarImageDomainEvent>
{
    private readonly IAccountsUnitOfWork _unit = unit;

    public async Task Handle(
        UserProfileUnlinkedFromAvatarImageDomainEvent notification,
        CancellationToken cancellationToken)
    {
        var integrationEvent1 = new UserAvatarChangedIntegrationEvent(
                notification.Id.Value, null);
        var message1 = OutboxMessage.FromIntegrationEvent(integrationEvent1);
        await _unit.OutboxMessages.AddAsync(message1, cancellationToken);

        var integrationEvent2 = new ImageLinkRemovedIntegrationEvent(
                notification.AvatarImageId.Value);
        var message2 = OutboxMessage.FromIntegrationEvent(integrationEvent2);
        await _unit.OutboxMessages.AddAsync(message2, cancellationToken);

        await _unit.CommitAsync(cancellationToken);
    }
}
