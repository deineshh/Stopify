using FluentAssertions;
using Moq;
using SpotifyClone.Catalog.Application.Abstractions.Data;
using SpotifyClone.Catalog.Application.Errors;
using SpotifyClone.Catalog.Application.Features.Tracks.Queries;
using SpotifyClone.Catalog.Application.Features.Tracks.Queries.ListIdsByGenre;
using SpotifyClone.Catalog.Domain.Aggregates.Genres.ValueObjects;
using SpotifyClone.Shared.BuildingBlocks.Application.Results;

namespace SpotifyClone.Catalog.Application.Tests.Features.Tracks.Queries.ListIdsByGenre;

public sealed class ListTrackIdsByGenreQueryHandlerTests
{
    private readonly GenreId _genreId = GenreId.New();
    private readonly Mock<IGenreReadService> _genreReadService = new();
    private readonly Mock<ITrackReadService> _trackReadService = new();

    private readonly ListTrackIdsByGenreQueryHandler _handler;

    public ListTrackIdsByGenreQueryHandlerTests()
        => _handler = new ListTrackIdsByGenreQueryHandler(_genreReadService.Object, _trackReadService.Object);

    [Fact]
    public async Task Handle_Should_ReturnTrackIds()
    {
        // Arrange
        Guid[] trackIds = [Guid.NewGuid(), Guid.NewGuid()];
        _genreReadService.Setup(x => x.ExistsAsync(_genreId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        _trackReadService.Setup(x => x.GetPublishedIdsByGenreAsync(_genreId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(trackIds);

        // Act
        Result<TrackIdList> result = await _handler.Handle(
            new ListTrackIdsByGenreQuery(_genreId.Value), CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.TrackIds.Should().Equal(trackIds);
    }

    [Fact]
    public async Task Handle_Should_ReturnFailure_When_GenreDoesNotExist()
    {
        // Act
        Result<TrackIdList> result = await _handler.Handle(
            new ListTrackIdsByGenreQuery(_genreId.Value), CancellationToken.None);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Errors.Should().ContainSingle(e => e == GenreErrors.NotFound);
    }
}
