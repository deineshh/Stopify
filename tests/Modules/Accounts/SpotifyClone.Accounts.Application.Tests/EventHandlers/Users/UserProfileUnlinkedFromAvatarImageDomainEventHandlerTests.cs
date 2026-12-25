using System.Text.Json;
using Moq;
using SpotifyClone.Accounts.Application.Abstractions;
using SpotifyClone.Accounts.Application.Abstractions.Repositories;
using SpotifyClone.Accounts.Application.EventHandlers.Users;
using SpotifyClone.Accounts.Domain.Aggregates.Users.Events;
using SpotifyClone.Shared.BuildingBlocks.Application.Outbox;
using SpotifyClone.Shared.IntegrationEvents.Accounts.Users;
using SpotifyClone.Shared.IntegrationEvents.Catalog.Albums;
using SpotifyClone.Shared.Kernel.IDs;

namespace SpotifyClone.Accounts.Application.Tests.EventHandlers.Users;

public sealed class UserProfileUnlinkedFromAvatarImageDomainEventHandlerTests
{
    [Fact]
    public async Task Handle_Should_ForgetPhoto_And_GiveUpItsImage()
    {
        // Arrange
        var userId = UserId.New();
        var imageId = ImageId.New();
        List<OutboxMessage> messages = [];

        var outboxMock = new Mock<IOutboxRepository>();
        outboxMock.Setup(o => o.AddAsync(It.IsAny<OutboxMessage>(), It.IsAny<CancellationToken>()))
            .Callback((OutboxMessage message, CancellationToken _) => messages.Add(message));

        var unitOfWorkMock = new Mock<IAccountsUnitOfWork>();
        unitOfWorkMock.Setup(u => u.OutboxMessages).Returns(outboxMock.Object);

        var handler = new UserProfileUnlinkedFromAvatarImageDomainEventHandler(unitOfWorkMock.Object);

        // Act
        await handler.Handle(
            new UserProfileUnlinkedFromAvatarImageDomainEvent(userId, imageId), CancellationToken.None);

        // Assert
        Assert.Equal(2, messages.Count);

        UserAvatarChangedIntegrationEvent? avatarChanged =
            JsonSerializer.Deserialize<UserAvatarChangedIntegrationEvent>(messages[0].Content);
        Assert.Equal(userId.Value, avatarChanged?.Id);
        Assert.Null(avatarChanged?.AvatarImageId);

        ImageLinkRemovedIntegrationEvent? linkRemoved =
            JsonSerializer.Deserialize<ImageLinkRemovedIntegrationEvent>(messages[1].Content);
        Assert.Equal(imageId.Value, linkRemoved?.ImageId);

        unitOfWorkMock.Verify(u => u.CommitAsync(It.IsAny<CancellationToken>()), Times.Once);
    }
}
