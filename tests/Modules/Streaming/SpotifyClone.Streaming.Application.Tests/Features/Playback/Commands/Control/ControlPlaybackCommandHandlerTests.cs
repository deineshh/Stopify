using FluentAssertions;
using Moq;
using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Primitives;
using SpotifyClone.Shared.BuildingBlocks.Application.Results;
using SpotifyClone.Shared.Kernel.IDs;
using SpotifyClone.Streaming.Application.Abstractions.Data;
using SpotifyClone.Streaming.Application.Abstractions.Services;
using SpotifyClone.Streaming.Application.Abstractions.Services.Models;
using SpotifyClone.Streaming.Application.Errors;
using SpotifyClone.Streaming.Application.Features.Playback.Commands.Control;
using SpotifyClone.Streaming.Application.Features.Playback.Queries;
using SpotifyClone.Streaming.Domain.ValueObjects;

namespace SpotifyClone.Streaming.Application.Tests.Features.Playback.Commands.Control;

public sealed class ControlPlaybackCommandHandlerTests
{
    private static readonly PlaybackControl Pause = new(PlaybackControlActions.Pause, null, null, null);

    private readonly UserId _userId = UserId.New();
    private readonly DeviceId _computer = DeviceId.New();
    private readonly DeviceId _phone = DeviceId.New();

    private readonly Mock<IPlaybackSessionReadService> _playbackSessionReadService = new();
    private readonly Mock<IConnectedDeviceRegistry> _connectedDevices = new();
    private readonly Mock<IStreamingNotificationClient> _notificationClient = new();
    private readonly Mock<ICurrentUser> _currentUser = new();

    private readonly ControlPlaybackCommandHandler _handler;

    public ControlPlaybackCommandHandlerTests()
    {
        _handler = new ControlPlaybackCommandHandler(
            _playbackSessionReadService.Object,
            _connectedDevices.Object,
            _notificationClient.Object,
            _currentUser.Object);

        _currentUser.SetupGet(x => x.IsAuthenticated).Returns(true);
        _currentUser.SetupGet(x => x.Id).Returns(_userId.Value);
        _playbackSessionReadService.Setup(x => x.GetDetails(_userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PlaybackSessionDetails(
                Guid.NewGuid(), _userId.Value, Guid.NewGuid(), _computer.Value, PlaybackContext.AlbumType, Guid.NewGuid(),
                0, true, false, "Off", DateTimeOffset.UtcNow, 0));
        _connectedDevices.Setup(x => x.GetAllByUserId(_userId))
            .Returns([new ConnectedDevice(_computer.Value, "Chrome on Windows", "computer")]);
    }

    [Fact]
    public async Task Handle_Should_TellDeviceThatPlays()
    {
        // Act
        Result<ControlPlaybackCommandResult> result = await _handler.Handle(
            new ControlPlaybackCommand(_phone.Value, Pause), CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        _notificationClient.Verify(
            x => x.SendPlaybackControlAsync(_userId, _computer, Pause, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_Should_ReturnFailure_When_ItPlaysOnDeviceThatAsks()
        => await ShouldFailAsync(_computer, PlaybackErrors.InvalidDevice);

    [Fact]
    public async Task Handle_Should_ReturnFailure_When_DeviceThatPlaysIsOffline()
    {
        _connectedDevices.Setup(x => x.GetAllByUserId(_userId)).Returns([]);

        await ShouldFailAsync(_phone, PlaybackErrors.DeviceNotConnected);
    }

    [Fact]
    public async Task Handle_Should_ReturnFailure_When_NothingPlays()
    {
        _playbackSessionReadService.Setup(x => x.GetDetails(_userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((PlaybackSessionDetails?)null);

        await ShouldFailAsync(_phone, PlaybackErrors.SessionNotFound);
    }

    private async Task ShouldFailAsync(DeviceId deviceId, Shared.BuildingBlocks.Application.Errors.Error error)
    {
        Result<ControlPlaybackCommandResult> result = await _handler.Handle(
            new ControlPlaybackCommand(deviceId.Value, Pause), CancellationToken.None);

        result.Errors.Should().ContainSingle(e => e == error);
        _notificationClient.VerifyNoOtherCalls();
    }
}
