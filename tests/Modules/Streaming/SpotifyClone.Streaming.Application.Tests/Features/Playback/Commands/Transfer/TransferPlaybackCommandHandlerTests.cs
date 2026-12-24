using FluentAssertions;
using Moq;
using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Primitives;
using SpotifyClone.Shared.BuildingBlocks.Application.Results;
using SpotifyClone.Shared.Kernel.IDs;
using SpotifyClone.Streaming.Application.Abstractions;
using SpotifyClone.Streaming.Application.Abstractions.Data;
using SpotifyClone.Streaming.Application.Abstractions.Services;
using SpotifyClone.Streaming.Application.Abstractions.Services.Models;
using SpotifyClone.Streaming.Application.Errors;
using SpotifyClone.Streaming.Application.Features.Playback.Commands.Transfer;
using SpotifyClone.Streaming.Domain.Aggregates.AudioAssets.ValueObjects;
using SpotifyClone.Streaming.Domain.Aggregates.PlaybackSessions;
using SpotifyClone.Streaming.Domain.Aggregates.PlaybackSessions.ValueObjects;
using SpotifyClone.Streaming.Domain.ValueObjects;

namespace SpotifyClone.Streaming.Application.Tests.Features.Playback.Commands.Transfer;

public sealed class TransferPlaybackCommandHandlerTests
{
    private readonly UserId _userId = UserId.New();
    private readonly TrackId _trackId = TrackId.New();
    private readonly DeviceId _computer = DeviceId.New();
    private readonly DeviceId _phone = DeviceId.New();
    private readonly PlaybackSession _session;

    private readonly Mock<IPlaybackSessionRepository> _playbackSessions = new();
    private readonly Mock<IStreamingUnitOfWork> _unit = new();
    private readonly Mock<IAudioAssetReadService> _audioAssetReadService = new();
    private readonly Mock<IFileStorage> _storage = new();
    private readonly Mock<ICurrentUser> _currentUser = new();
    private readonly Mock<IConnectedDeviceRegistry> _connectedDevices = new();
    private readonly Mock<IStreamingNotificationClient> _notificationClient = new();

    private readonly TransferPlaybackCommandHandler _handler;

    public TransferPlaybackCommandHandlerTests()
    {
        _handler = new TransferPlaybackCommandHandler(
            _unit.Object,
            _audioAssetReadService.Object,
            _storage.Object,
            _currentUser.Object,
            _connectedDevices.Object,
            _notificationClient.Object);

        _session = PlaybackSession.Create(
            PlaybackSessionId.New(), _userId, null, _computer, PlaybackContext.Album(Guid.NewGuid()),
            DateTimeOffset.UtcNow, [_trackId]);

        _unit.SetupGet(x => x.PlaybackSessions).Returns(_playbackSessions.Object);
        _playbackSessions.Setup(x => x.GetByUserIdAsync(_userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(_session);
        _audioAssetReadService.Setup(x => x.GetByTrackId(_trackId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(AudioAssetId.New());
        _storage.Setup(x => x.GetAudioRootPath()).Returns("/audio");
        _currentUser.SetupGet(x => x.IsAuthenticated).Returns(true);
        _currentUser.SetupGet(x => x.Id).Returns(_userId.Value);
        _connectedDevices.Setup(x => x.GetAllByUserId(_userId))
            .Returns([new ConnectedDevice(_phone.Value, "Safari on iOS", "smartphone")]);
    }

    [Fact]
    public async Task Handle_Should_StopOldDeviceAndStartNewOne_When_MovedToAnotherDevice()
    {
        // Act
        Result<TransferPlaybackCommandResult> result = await _handler.Handle(
            new TransferPlaybackCommand(_computer.Value, _phone.Value), CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.TrackId.Should().Be(_trackId.Value);
        _session.DeviceId.Should().Be(_phone);
        _playbackSessions.Verify(x => x.SaveAsync(_session, It.IsAny<CancellationToken>()), Times.Once);
        _notificationClient.Verify(
            x => x.SendStopPlaybackSignalAsync(_userId, _computer, It.IsAny<CancellationToken>()), Times.Once);
        _notificationClient.Verify(
            x => x.SendStartPlaybackSignalAsync(_userId, _phone, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_Should_OnlyStopOldDevice_When_DeviceTakesPlaybackItself()
    {
        // Arrange
        _connectedDevices.Setup(x => x.GetAllByUserId(_userId)).Returns([]);

        // Act
        Result<TransferPlaybackCommandResult> result = await _handler.Handle(
            new TransferPlaybackCommand(_phone.Value, _phone.Value), CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        _session.DeviceId.Should().Be(_phone);
        _notificationClient.Verify(
            x => x.SendStopPlaybackSignalAsync(_userId, _computer, It.IsAny<CancellationToken>()), Times.Once);
        _notificationClient.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Handle_Should_TellNobody_When_PlaybackIsThereAlready()
    {
        // Act
        Result<TransferPlaybackCommandResult> result = await _handler.Handle(
            new TransferPlaybackCommand(_computer.Value, _computer.Value), CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        _notificationClient.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Handle_Should_ReturnFailure_When_DeviceIsNotConnected()
    {
        // Act
        Result<TransferPlaybackCommandResult> result = await _handler.Handle(
            new TransferPlaybackCommand(_computer.Value, Guid.NewGuid()), CancellationToken.None);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Errors.Should().ContainSingle(e => e == PlaybackErrors.DeviceNotConnected);
        _session.DeviceId.Should().Be(_computer);
        _notificationClient.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Handle_Should_ReturnFailure_When_NothingWasPlayedYet()
    {
        // Arrange
        _playbackSessions.Setup(x => x.GetByUserIdAsync(_userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((PlaybackSession?)null);

        // Act
        Result<TransferPlaybackCommandResult> result = await _handler.Handle(
            new TransferPlaybackCommand(_computer.Value, _phone.Value), CancellationToken.None);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Errors.Should().ContainSingle(e => e == PlaybackErrors.SessionNotFound);
    }
}
