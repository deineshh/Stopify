using FluentAssertions;
using Moq;
using SpotifyClone.Shared.BuildingBlocks.Application.Results;
using SpotifyClone.Shared.Kernel.IDs;
using SpotifyClone.Streaming.Application.Abstractions.Data;
using SpotifyClone.Streaming.Application.Abstractions.Services;
using SpotifyClone.Streaming.Application.Abstractions.Services.Models;
using SpotifyClone.Streaming.Application.Features.Playback.Queries;
using SpotifyClone.Streaming.Application.Features.Playback.Queries.ListActivity;

namespace SpotifyClone.Streaming.Application.Tests.Features.Playback.Queries.ListActivity;

public sealed class ListUserActivityQueryHandlerTests
{
    private readonly UserId _userId = UserId.New();
    private readonly UserId _otherUserId = UserId.New();
    private readonly Guid _deviceId = Guid.NewGuid();
    private readonly Guid _playingTrackId = Guid.NewGuid();

    private readonly Mock<IPlaybackHistoryEntryReadService> _playbackHistoryEntryReadService = new();
    private readonly Mock<IPlaybackSessionReadService> _playbackSessionReadService = new();
    private readonly Mock<IConnectedDeviceRegistry> _connectedDevices = new();

    private readonly ListUserActivityQueryHandler _handler;

    public ListUserActivityQueryHandlerTests()
    {
        _connectedDevices
            .Setup(x => x.GetAllByUserId(It.IsAny<UserId>()))
            .Returns([]);

        _handler = new ListUserActivityQueryHandler(
            _playbackHistoryEntryReadService.Object,
            _playbackSessionReadService.Object,
            _connectedDevices.Object);
    }

    [Fact]
    public async Task Handle_Should_ReturnWhoIsListeningFirst_WithTheTrackThatPlays()
    {
        // Arrange
        UserActivitySummary justPlayed = new(_otherUserId.Value, Guid.NewGuid(), DateTimeOffset.UtcNow, false);
        UserActivitySummary earlier = new(_userId.Value, Guid.NewGuid(), DateTimeOffset.UtcNow.AddHours(-3), false);
        SetupLastPlayed(justPlayed, earlier);
        SetupSession(isPlaying: true);
        _connectedDevices
            .Setup(x => x.GetAllByUserId(_userId))
            .Returns([new ConnectedDevice(_deviceId, "Chrome on Windows", "computer")]);

        // Act
        Result<UserActivityList> result = await _handler.Handle(
            new ListUserActivityQuery([_userId.Value, _otherUserId.Value]), CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Activities.Should().HaveCount(2);
        result.Value.Activities[0].Should().BeEquivalentTo(new
        {
            UserId = _userId.Value,
            TrackId = _playingTrackId,
            IsPlaying = true
        });
        result.Value.Activities[1].Should().Be(justPlayed);
    }

    [Theory]
    [InlineData(false, true)]
    [InlineData(true, false)]
    public async Task Handle_Should_ReturnWhatWasPlayedLast_When_PausedOrTheDeviceIsGone(bool isPlaying, bool isOnline)
    {
        // Arrange
        UserActivitySummary lastPlayed = new(_userId.Value, Guid.NewGuid(), DateTimeOffset.UtcNow.AddHours(-3), false);
        SetupLastPlayed(lastPlayed);
        SetupSession(isPlaying);
        _connectedDevices
            .Setup(x => x.GetAllByUserId(_userId))
            .Returns(isOnline ? [new ConnectedDevice(_deviceId, "Chrome on Windows", "computer")] : []);

        // Act
        Result<UserActivityList> result = await _handler.Handle(
            new ListUserActivityQuery([_userId.Value]), CancellationToken.None);

        // Assert
        result.Value.Activities.Should().Equal(lastPlayed);
    }

    [Fact]
    public async Task Handle_Should_ReturnNothing_When_ThereAreNoUsers()
    {
        // Act
        Result<UserActivityList> result = await _handler.Handle(
            new ListUserActivityQuery([]), CancellationToken.None);

        // Assert
        result.Value.Activities.Should().BeEmpty();

        _playbackHistoryEntryReadService.VerifyNoOtherCalls();
    }

    private void SetupLastPlayed(params UserActivitySummary[] activities)
        => _playbackHistoryEntryReadService
            .Setup(x => x.ListLastPlayedAsync(
                It.IsAny<IReadOnlyCollection<UserId>>(),
                It.Is<DateTimeOffset>(since => since > DateTimeOffset.UtcNow.AddDays(-31)),
                50,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(activities);

    private void SetupSession(bool isPlaying)
        => _playbackSessionReadService
            .Setup(x => x.GetDetails(_userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PlaybackSessionDetails(
                Guid.NewGuid(), _userId.Value, _playingTrackId, _deviceId, "album", Guid.NewGuid(),
                1000, isPlaying, false, "Off", DateTimeOffset.UtcNow.AddMinutes(-1), 60_000));
}
