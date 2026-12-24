using FluentAssertions;
using Moq;
using SpotifyClone.Catalog.Application.Abstractions.Data;
using SpotifyClone.Catalog.Application.Errors;
using SpotifyClone.Catalog.Application.Features.Tracks.Queries;
using SpotifyClone.Catalog.Application.Features.Tracks.Queries.ListSimilar;
using SpotifyClone.Shared.BuildingBlocks.Application.Results;
using SpotifyClone.Shared.Kernel.IDs;

namespace SpotifyClone.Catalog.Application.Tests.Features.Tracks.Queries.ListSimilar;

public sealed class ListSimilarTracksQueryHandlerTests
{
    private readonly TrackId _trackId = TrackId.New();
    private readonly Mock<ITrackReadService> _trackReadService = new();

    private readonly ListSimilarTracksQueryHandler _handler;

    public ListSimilarTracksQueryHandlerTests()
        => _handler = new ListSimilarTracksQueryHandler(_trackReadService.Object);

    [Fact]
    public async Task Handle_Should_ReturnSimilarTracks()
    {
        // Arrange
        SimilarTrack[] similar = [new(Guid.NewGuid(), [Guid.NewGuid()], 5)];
        _trackReadService.Setup(x => x.ExistsAsync(_trackId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _trackReadService.Setup(x => x.ListSimilarAsync(_trackId, 20, It.IsAny<CancellationToken>()))
            .ReturnsAsync(similar);

        // Act
        Result<SimilarTrackList> result = await _handler.Handle(
            new ListSimilarTracksQuery(_trackId.Value, 20), CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Tracks.Should().Equal(similar);
    }

    [Fact]
    public async Task Handle_Should_ReturnFailure_When_TrackDoesNotExist()
    {
        // Act
        Result<SimilarTrackList> result = await _handler.Handle(
            new ListSimilarTracksQuery(_trackId.Value, 20), CancellationToken.None);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Errors.Should().ContainSingle(e => e == TrackErrors.NotFound);
    }
}
