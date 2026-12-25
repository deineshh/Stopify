using FluentAssertions;
using Moq;
using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Primitives;
using SpotifyClone.Shared.BuildingBlocks.Application.Results;
using SpotifyClone.Shared.Kernel.IDs;
using SpotifyClone.Streaming.Application.Abstractions.Data;
using SpotifyClone.Streaming.Application.Errors;
using SpotifyClone.Streaming.Application.Features.Playback.Queries;
using SpotifyClone.Streaming.Application.Features.Playback.Queries.ListTop;

namespace SpotifyClone.Streaming.Application.Tests.Features.Playback.Queries.ListTop;

public sealed class ListTopTracksQueryHandlerTests
{
    private readonly UserId _userId = UserId.New();

    private readonly Mock<IPlaybackHistoryEntryReadService> _playbackHistoryEntryReadService = new();
    private readonly Mock<ICurrentUser> _currentUser = new();

    private readonly ListTopTracksQueryHandler _handler;

    public ListTopTracksQueryHandlerTests()
        => _handler = new ListTopTracksQueryHandler(
            _playbackHistoryEntryReadService.Object,
            _currentUser.Object);

    [Fact]
    public async Task Handle_Should_ReturnOnlyWhatUserPlayedLately()
    {
        // Arrange
        TrackPlaysSummary lately = new(Guid.NewGuid(), 3, 4);
        TrackPlaysSummary longAgo = new(Guid.NewGuid(), 0, 90);
        DateTimeOffset recentSince = DateTimeOffset.UtcNow.AddDays(-28);

        _currentUser.SetupGet(x => x.IsAuthenticated).Returns(true);
        _currentUser.SetupGet(x => x.Id).Returns(_userId.Value);
        _playbackHistoryEntryReadService
            .Setup(x => x.ListMostPlayedTracksByUserAsync(
                _userId,
                It.Is<DateTimeOffset>(since => (since - recentSince).Duration() < TimeSpan.FromMinutes(1)),
                10,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([lately, longAgo]);

        // Act
        Result<TrackPlaysList> result = await _handler.Handle(
            new ListTopTracksQuery(10), CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Tracks.Should().Equal(lately);
    }

    [Fact]
    public async Task Handle_Should_ReturnFailure_When_NotLoggedIn()
    {
        // Act
        Result<TrackPlaysList> result = await _handler.Handle(
            new ListTopTracksQuery(10), CancellationToken.None);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Errors.Should().Contain(PlaybackErrors.NotLoggedIn);
        _playbackHistoryEntryReadService.VerifyNoOtherCalls();
    }
}
