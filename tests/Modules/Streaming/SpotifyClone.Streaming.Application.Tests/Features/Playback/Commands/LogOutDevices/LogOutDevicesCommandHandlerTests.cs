using FluentAssertions;
using Moq;
using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Primitives;
using SpotifyClone.Shared.BuildingBlocks.Application.Results;
using SpotifyClone.Shared.Kernel.IDs;
using SpotifyClone.Streaming.Application.Abstractions;
using SpotifyClone.Streaming.Application.Abstractions.Services;
using SpotifyClone.Streaming.Application.Errors;
using SpotifyClone.Streaming.Application.Features.Playback.Commands.LogOutDevices;
using SpotifyClone.Streaming.Domain.Aggregates.PlaybackSessions;
using SpotifyClone.Streaming.Domain.Aggregates.PlaybackSessions.ValueObjects;
using SpotifyClone.Streaming.Domain.ValueObjects;

namespace SpotifyClone.Streaming.Application.Tests.Features.Playback.Commands.LogOutDevices;

public sealed class LogOutDevicesCommandHandlerTests
{
    private readonly UserId _userId = UserId.New();

    private readonly Mock<IPlaybackSessionRepository> _playbackSessions = new();
    private readonly Mock<IStreamingUnitOfWork> _unit = new();
    private readonly Mock<IStreamingNotificationClient> _notificationClient = new();
    private readonly Mock<ICurrentUser> _currentUser = new();

    private readonly LogOutDevicesCommandHandler _handler;

    public LogOutDevicesCommandHandlerTests()
    {
        _handler = new LogOutDevicesCommandHandler(
            _unit.Object,
            _notificationClient.Object,
            _currentUser.Object);

        _unit.SetupGet(x => x.PlaybackSessions).Returns(_playbackSessions.Object);
        _currentUser.SetupGet(x => x.IsAuthenticated).Returns(true);
        _currentUser.SetupGet(x => x.Id).Returns(_userId.Value);
    }

    [Fact]
    public async Task Handle_Should_StopMusicAndTellDevices()
    {
        // Arrange
        var session = PlaybackSession.Create(
            PlaybackSessionId.New(), _userId, null, DeviceId.New(), PlaybackContext.Album(Guid.NewGuid()),
            DateTimeOffset.UtcNow, [TrackId.New()]);
        _playbackSessions.Setup(x => x.GetByUserIdAsync(_userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(session);

        // Act
        Result<LogOutDevicesCommandResult> result = await _handler.Handle(
            new LogOutDevicesCommand(), CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        session.IsPlaying.Should().BeFalse();
        _playbackSessions.Verify(x => x.SaveAsync(session, It.IsAny<CancellationToken>()), Times.Once);
        _notificationClient.Verify(x => x.SendLogoutSignalAsync(_userId, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_Should_TellDevices_When_NothingWasPlayedYet()
    {
        // Act
        Result<LogOutDevicesCommandResult> result = await _handler.Handle(
            new LogOutDevicesCommand(), CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        _notificationClient.Verify(x => x.SendLogoutSignalAsync(_userId, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_Should_ReturnFailure_When_NotLoggedIn()
    {
        // Arrange
        _currentUser.SetupGet(x => x.IsAuthenticated).Returns(false);

        // Act
        Result<LogOutDevicesCommandResult> result = await _handler.Handle(
            new LogOutDevicesCommand(), CancellationToken.None);

        // Assert
        result.Errors.Should().Contain(PlaybackErrors.NotLoggedIn);
        _notificationClient.VerifyNoOtherCalls();
    }
}
