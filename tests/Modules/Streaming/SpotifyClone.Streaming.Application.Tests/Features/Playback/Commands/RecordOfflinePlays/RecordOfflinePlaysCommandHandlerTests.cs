using FluentAssertions;
using Moq;
using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Primitives;
using SpotifyClone.Shared.BuildingBlocks.Application.Results;
using SpotifyClone.Shared.Kernel.IDs;
using SpotifyClone.Streaming.Application.Abstractions;
using SpotifyClone.Streaming.Application.Abstractions.Data;
using SpotifyClone.Streaming.Application.Errors;
using SpotifyClone.Streaming.Application.Features.Playback.Commands.RecordOfflinePlays;
using SpotifyClone.Streaming.Domain.Aggregates.AudioAssets.ValueObjects;
using SpotifyClone.Streaming.Domain.Aggregates.PlaybackHistoryEntries;
using SpotifyClone.Streaming.Domain.Aggregates.PlaybackHistoryEntries.ValueObjects;
using SpotifyClone.Streaming.Domain.ValueObjects;

namespace SpotifyClone.Streaming.Application.Tests.Features.Playback.Commands.RecordOfflinePlays;

public sealed class RecordOfflinePlaysCommandHandlerTests
{
    private readonly Mock<IStreamingUnitOfWork> _unit = new();
    private readonly Mock<IPlaybackHistoryEntryReadService> _historyReadService = new();
    private readonly Mock<IAudioAssetReadService> _audioAssetReadService = new();
    private readonly Mock<ICurrentUser> _currentUser = new();
    private readonly List<PlaybackHistoryEntry> _recorded = [];

    private readonly RecordOfflinePlaysCommandHandler _handler;

    private readonly Guid _userId = Guid.NewGuid();
    private readonly Guid _trackId = Guid.NewGuid();
    private readonly Guid _albumId = Guid.NewGuid();

    public RecordOfflinePlaysCommandHandlerTests()
    {
        _handler = new RecordOfflinePlaysCommandHandler(
            _unit.Object,
            _historyReadService.Object,
            _audioAssetReadService.Object,
            _currentUser.Object);

        _currentUser.SetupGet(x => x.IsAuthenticated).Returns(true);
        _currentUser.SetupGet(x => x.Id).Returns(_userId);
        _unit
            .Setup(x => x.PlaybackHistoryEntries.AddAsync(It.IsAny<PlaybackHistoryEntry>(), It.IsAny<CancellationToken>()))
            .Callback((PlaybackHistoryEntry entry, CancellationToken _) => _recorded.Add(entry));
        _audioAssetReadService
            .Setup(x => x.ListUploadedByTrackIdsAsync(
                It.IsAny<IReadOnlyCollection<TrackId>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<TrackId, AudioAssetId> { [TrackId.From(_trackId)] = AudioAssetId.New() });
        SetUpRecordedIds();
    }

    [Fact]
    public async Task Handle_Should_RecordPlays_AsTheyWerePlayed()
    {
        // Arrange
        OfflinePlay play = CreatePlay();

        // Act
        Result<RecordOfflinePlaysCommandResult> result = await HandleAsync(play);

        // Assert
        result.IsSuccess.Should().BeTrue();
        PlaybackHistoryEntry entry = _recorded.Should().ContainSingle().Subject;
        entry.Id.Value.Should().Be(play.Id);
        entry.UserId.Value.Should().Be(_userId);
        entry.TrackId.Value.Should().Be(_trackId);
        entry.Context.Should().Be(PlaybackContext.Album(_albumId));
        entry.PlayedAtUtc.Should().Be(play.PlayedAtUtc);
    }

    [Fact]
    public async Task Handle_Should_RecordPlayOnce_When_ItIsReportedAgain()
    {
        // Arrange
        OfflinePlay recordedBefore = CreatePlay();
        OfflinePlay play = CreatePlay();
        SetUpRecordedIds(recordedBefore.Id);

        // Act
        Result<RecordOfflinePlaysCommandResult> result = await HandleAsync(recordedBefore, play, play);

        // Assert
        result.IsSuccess.Should().BeTrue();
        _recorded.Should().ContainSingle().Which.Id.Value.Should().Be(play.Id);
    }

    [Fact]
    public async Task Handle_Should_LeaveOutTracks_ThatDoNotExistAnyMore()
    {
        // Act
        Result<RecordOfflinePlaysCommandResult> result = await HandleAsync(
            CreatePlay() with { TrackId = Guid.NewGuid() });

        // Assert
        result.IsSuccess.Should().BeTrue();
        _recorded.Should().BeEmpty();
    }

    [Fact]
    public async Task Handle_Should_UseNow_When_DeviceClockIsAhead()
    {
        // Act
        Result<RecordOfflinePlaysCommandResult> result = await HandleAsync(
            CreatePlay() with { PlayedAtUtc = DateTimeOffset.UtcNow.AddHours(3) });

        // Assert
        result.IsSuccess.Should().BeTrue();
        _recorded.Should().ContainSingle()
            .Which.PlayedAtUtc.Should().BeCloseTo(DateTimeOffset.UtcNow, TimeSpan.FromMinutes(1));
    }

    [Fact]
    public async Task Handle_Should_ReturnFailure_When_NotLoggedIn()
    {
        // Arrange
        _currentUser.SetupGet(x => x.IsAuthenticated).Returns(false);

        // Act
        Result<RecordOfflinePlaysCommandResult> result = await HandleAsync(CreatePlay());

        // Assert
        result.Errors.Should().Contain(PlaybackErrors.NotLoggedIn);
        _recorded.Should().BeEmpty();
    }

    private OfflinePlay CreatePlay()
        => new(Guid.NewGuid(), _trackId, PlaybackContext.AlbumType, _albumId, DateTimeOffset.UtcNow.AddDays(-2));

    private Task<Result<RecordOfflinePlaysCommandResult>> HandleAsync(params OfflinePlay[] plays)
        => _handler.Handle(new RecordOfflinePlaysCommand(plays), CancellationToken.None);

    private void SetUpRecordedIds(params Guid[] ids)
        => _historyReadService
            .Setup(x => x.ListExistingIdsAsync(
                It.IsAny<IReadOnlyCollection<PlaybackHistoryEntryId>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(ids.Select(PlaybackHistoryEntryId.From).ToHashSet());
}
