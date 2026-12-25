using FluentAssertions;
using Moq;
using SpotifyClone.Catalog.Application.Abstractions;
using SpotifyClone.Catalog.Application.Abstractions.Repositories;
using SpotifyClone.Catalog.Application.EventHandlers.Tracks;
using SpotifyClone.Catalog.Domain.Aggregates.Lyrics;
using SpotifyClone.Catalog.Domain.Aggregates.Tracks.Events;
using SpotifyClone.Shared.BuildingBlocks.Application.Outbox;
using SpotifyClone.Shared.IntegrationEvents.Catalog.Tracks;
using SpotifyClone.Shared.Kernel.IDs;

namespace SpotifyClone.Catalog.Application.Tests.EventHandlers.Tracks;

public sealed class TrackTitleCorrectedDomainEventHandlerTests
{
    private readonly Mock<ICatalogUnitOfWork> _unit = new();
    private readonly Mock<ILyricsSearchRepository> _searches = new();
    private readonly Mock<IOutboxRepository> _outbox = new();

    private readonly TrackId _trackId = TrackId.New();

    private readonly TrackTitleCorrectedDomainEventHandler _handler;

    public TrackTitleCorrectedDomainEventHandlerTests()
    {
        _unit.SetupGet(x => x.LyricsSearches).Returns(_searches.Object);
        _unit.SetupGet(x => x.OutboxMessages).Returns(_outbox.Object);

        _handler = new TrackTitleCorrectedDomainEventHandler(_unit.Object);
    }

    [Fact]
    public async Task Handle_Should_TellOtherModules()
    {
        // Act
        await _handler.Handle(new TrackTitleCorrectedDomainEvent(_trackId, "New"), CancellationToken.None);

        // Assert
        _outbox.Verify(
            x => x.AddAsync(
                It.Is<OutboxMessage>(m => m.Type.Contains(nameof(TrackTitleChangedIntegrationEvent))),
                It.IsAny<CancellationToken>()),
            Times.Once);
        _unit.Verify(x => x.CommitAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_Should_LookForLyricsAgain_When_NoneWereFoundYet()
    {
        // Arrange
        var search = LyricsSearch.Create(_trackId);
        search.MarkAsNotFound();
        _searches
            .Setup(x => x.GetByTrackIdAsync(_trackId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(search);

        // Act
        await _handler.Handle(new TrackTitleCorrectedDomainEvent(_trackId, "New"), CancellationToken.None);

        // Assert
        search.Attempts.Should().Be(0);
        search.NextAttemptAt.Should().BeOnOrBefore(DateTimeOffset.UtcNow);
    }
}
