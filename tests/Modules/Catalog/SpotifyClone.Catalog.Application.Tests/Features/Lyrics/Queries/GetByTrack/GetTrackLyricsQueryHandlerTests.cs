using FluentAssertions;
using Moq;
using SpotifyClone.Catalog.Application.Abstractions.Data;
using SpotifyClone.Catalog.Application.Errors;
using SpotifyClone.Catalog.Application.Features.Lyrics.Queries;
using SpotifyClone.Catalog.Application.Features.Lyrics.Queries.GetByTrack;
using SpotifyClone.Shared.BuildingBlocks.Application.Results;
using SpotifyClone.Shared.Kernel.IDs;

namespace SpotifyClone.Catalog.Application.Tests.Features.Lyrics.Queries.GetByTrack;

public sealed class GetTrackLyricsQueryHandlerTests
{
    private readonly Mock<ITrackLyricsReadService> _trackLyricsReadService = new();
    private readonly Mock<ITrackReadService> _trackReadService = new();

    private readonly TrackId _trackId = TrackId.New();

    private readonly GetTrackLyricsQueryHandler _handler;

    public GetTrackLyricsQueryHandlerTests()
        => _handler = new GetTrackLyricsQueryHandler(
            _trackLyricsReadService.Object, _trackReadService.Object);

    [Fact]
    public async Task Handle_Should_ReturnLyrics()
    {
        // Arrange
        var lyrics = new TrackLyricsDetails(_trackId.Value, false, null, [new("A line", null)]);
        _trackLyricsReadService
            .Setup(x => x.GetDetailsAsync(_trackId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(lyrics);

        // Act
        Result<TrackLyricsDetails> result = await _handler.Handle(
            new GetTrackLyricsQuery(_trackId.Value), CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Should().Be(lyrics);
    }

    [Fact]
    public async Task Handle_Should_ReturnLyricsNotFound_When_TrackHasNoLyrics()
    {
        // Arrange
        _trackReadService
            .Setup(x => x.ExistsAsync(_trackId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        // Act
        Result<TrackLyricsDetails> result = await _handler.Handle(
            new GetTrackLyricsQuery(_trackId.Value), CancellationToken.None);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Errors.Should().ContainSingle(e => e == LyricsErrors.NotFound);
    }

    [Fact]
    public async Task Handle_Should_ReturnTrackNotFound_When_TrackDoesNotExist()
    {
        // Act
        Result<TrackLyricsDetails> result = await _handler.Handle(
            new GetTrackLyricsQuery(_trackId.Value), CancellationToken.None);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Errors.Should().ContainSingle(e => e == TrackErrors.NotFound);
    }
}
