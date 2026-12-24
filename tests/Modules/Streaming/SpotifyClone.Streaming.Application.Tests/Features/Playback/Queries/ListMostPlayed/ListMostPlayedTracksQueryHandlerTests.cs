using FluentAssertions;
using Moq;
using SpotifyClone.Shared.BuildingBlocks.Application.Results;
using SpotifyClone.Shared.Kernel.IDs;
using SpotifyClone.Streaming.Application.Abstractions.Data;
using SpotifyClone.Streaming.Application.Features.Playback.Queries;
using SpotifyClone.Streaming.Application.Features.Playback.Queries.ListMostPlayed;

namespace SpotifyClone.Streaming.Application.Tests.Features.Playback.Queries.ListMostPlayed;

public sealed class ListMostPlayedTracksQueryHandlerTests
{
    private readonly Mock<IPlaybackHistoryEntryReadService> _playbackHistoryEntryReadService = new();

    private readonly ListMostPlayedTracksQueryHandler _handler;

    public ListMostPlayedTracksQueryHandlerTests()
        => _handler = new ListMostPlayedTracksQueryHandler(_playbackHistoryEntryReadService.Object);

    [Fact]
    public async Task Handle_Should_LookAtGivenTracks_And_CountLastFourWeeksAsRecent()
    {
        // Arrange
        Guid[] trackIds = [Guid.NewGuid(), Guid.NewGuid()];
        TrackPlaysSummary[] plays = [new(trackIds[1], 2, 5)];
        DateTimeOffset recentSince = DateTimeOffset.UtcNow.AddDays(-28);

        _playbackHistoryEntryReadService
            .Setup(x => x.ListMostPlayedTracksAsync(
                It.Is<IReadOnlyCollection<TrackId>>(ids => ids.Select(id => id.Value).SequenceEqual(trackIds)),
                It.Is<DateTimeOffset>(since => (since - recentSince).Duration() < TimeSpan.FromMinutes(1)),
                10,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(plays);

        // Act
        Result<TrackPlaysList> result = await _handler.Handle(
            new ListMostPlayedTracksQuery(10, trackIds), CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Tracks.Should().Equal(plays);
    }

    [Fact]
    public async Task Handle_Should_LookAtAllTracks_When_NoneAreGiven()
    {
        // Arrange
        TrackPlaysSummary[] plays = [new(Guid.NewGuid(), 1, 1)];
        _playbackHistoryEntryReadService
            .Setup(x => x.ListMostPlayedTracksAsync(
                null, It.IsAny<DateTimeOffset>(), 5, It.IsAny<CancellationToken>()))
            .ReturnsAsync(plays);

        // Act
        Result<TrackPlaysList> result = await _handler.Handle(
            new ListMostPlayedTracksQuery(5), CancellationToken.None);

        // Assert
        result.Value.Tracks.Should().Equal(plays);
    }

    [Fact]
    public async Task Handle_Should_ReturnNothing_When_ListOfTracksIsEmpty()
    {
        // Act
        Result<TrackPlaysList> result = await _handler.Handle(
            new ListMostPlayedTracksQuery(5, []), CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Tracks.Should().BeEmpty();

        _playbackHistoryEntryReadService.VerifyNoOtherCalls();
    }
}
