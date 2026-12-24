using FluentAssertions;
using Moq;
using SpotifyClone.Catalog.Application.Abstractions.Data;
using SpotifyClone.Catalog.Application.Errors;
using SpotifyClone.Catalog.Application.Features.Tracks.Queries;
using SpotifyClone.Catalog.Application.Features.Tracks.Queries.ListIdsByMood;
using SpotifyClone.Catalog.Domain.Aggregates.Moods.ValueObjects;
using SpotifyClone.Shared.BuildingBlocks.Application.Results;

namespace SpotifyClone.Catalog.Application.Tests.Features.Tracks.Queries.ListIdsByMood;

public sealed class ListTrackIdsByMoodQueryHandlerTests
{
    private readonly MoodId _moodId = MoodId.New();
    private readonly Mock<IMoodReadService> _moodReadService = new();
    private readonly Mock<ITrackReadService> _trackReadService = new();

    private readonly ListTrackIdsByMoodQueryHandler _handler;

    public ListTrackIdsByMoodQueryHandlerTests()
        => _handler = new ListTrackIdsByMoodQueryHandler(_moodReadService.Object, _trackReadService.Object);

    [Fact]
    public async Task Handle_Should_ReturnTrackIds()
    {
        // Arrange
        Guid[] trackIds = [Guid.NewGuid(), Guid.NewGuid()];
        _moodReadService.Setup(x => x.ExistsAsync(_moodId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _trackReadService.Setup(x => x.GetPublishedIdsByMoodAsync(_moodId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(trackIds);

        // Act
        Result<TrackIdList> result = await _handler.Handle(
            new ListTrackIdsByMoodQuery(_moodId.Value), CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.TrackIds.Should().Equal(trackIds);
    }

    [Fact]
    public async Task Handle_Should_ReturnFailure_When_MoodDoesNotExist()
    {
        // Act
        Result<TrackIdList> result = await _handler.Handle(
            new ListTrackIdsByMoodQuery(_moodId.Value), CancellationToken.None);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Errors.Should().ContainSingle(e => e == MoodErrors.NotFound);
    }
}
