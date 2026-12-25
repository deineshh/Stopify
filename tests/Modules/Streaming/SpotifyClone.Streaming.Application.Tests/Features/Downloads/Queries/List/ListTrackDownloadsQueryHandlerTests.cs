using FluentAssertions;
using Moq;
using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Primitives;
using SpotifyClone.Shared.BuildingBlocks.Application.Results;
using SpotifyClone.Shared.Kernel.IDs;
using SpotifyClone.Streaming.Application.Abstractions.Data;
using SpotifyClone.Streaming.Application.Abstractions.Services;
using SpotifyClone.Streaming.Application.Errors;
using SpotifyClone.Streaming.Application.Features.Downloads.Queries;
using SpotifyClone.Streaming.Application.Features.Downloads.Queries.List;
using SpotifyClone.Streaming.Domain.Aggregates.AudioAssets.ValueObjects;

namespace SpotifyClone.Streaming.Application.Tests.Features.Downloads.Queries.List;

public sealed class ListTrackDownloadsQueryHandlerTests
{
    private readonly Mock<IAudioAssetReadService> _audioAssetReadService = new();
    private readonly Mock<IFileStorage> _storage = new();
    private readonly Mock<ICurrentUser> _currentUser = new();

    private readonly ListTrackDownloadsQueryHandler _handler;

    public ListTrackDownloadsQueryHandlerTests()
    {
        _handler = new ListTrackDownloadsQueryHandler(
            _audioAssetReadService.Object,
            _storage.Object,
            _currentUser.Object);

        _storage.Setup(x => x.GetAudioRootPath()).Returns("/audio");
        _currentUser.SetupGet(x => x.IsAuthenticated).Returns(true);
        _currentUser.SetupGet(x => x.IsPremium).Returns(true);
    }

    [Theory]
    [InlineData(DownloadQuality.Normal, "media_0.m3u8")]
    [InlineData(DownloadQuality.High, "media_1.m3u8")]
    public async Task Handle_Should_ReturnPlaylistOfQuality_For_TracksWithAudio(DownloadQuality quality, string playlist)
    {
        // Arrange
        var withAudio = TrackId.New();
        var withoutAudio = TrackId.New();
        var audioId = AudioAssetId.New();
        _audioAssetReadService
            .Setup(x => x.ListUploadedByTrackIdsAsync(
                It.Is<IReadOnlyCollection<TrackId>>(ids => ids.SequenceEqual(new[] { withAudio, withoutAudio })),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<TrackId, AudioAssetId> { [withAudio] = audioId });

        // Act
        Result<TrackDownloadList> result = await _handler.Handle(
            new ListTrackDownloadsQuery([withAudio.Value, withoutAudio.Value, withAudio.Value], quality),
            CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Tracks.Should().Equal(
            new TrackDownload(withAudio.Value, $"/audio/{audioId.Value}/{playlist}"));
        result.Value.ValidUntilUtc.Should().BeCloseTo(DateTimeOffset.UtcNow.AddDays(30), TimeSpan.FromMinutes(1));
    }

    [Fact]
    public async Task Handle_Should_ReturnFailure_When_UserHasNoPremium()
    {
        // Arrange
        _currentUser.SetupGet(x => x.IsPremium).Returns(false);

        // Act
        Result<TrackDownloadList> result = await _handler.Handle(
            new ListTrackDownloadsQuery([Guid.NewGuid()], DownloadQuality.High), CancellationToken.None);

        // Assert
        result.Errors.Should().Contain(DownloadErrors.PremiumRequired);
        _audioAssetReadService.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Handle_Should_ReturnFailure_When_NotLoggedIn()
    {
        // Arrange
        _currentUser.SetupGet(x => x.IsAuthenticated).Returns(false);

        // Act
        Result<TrackDownloadList> result = await _handler.Handle(
            new ListTrackDownloadsQuery([Guid.NewGuid()], DownloadQuality.High), CancellationToken.None);

        // Assert
        result.Errors.Should().Contain(DownloadErrors.NotLoggedIn);
    }
}
