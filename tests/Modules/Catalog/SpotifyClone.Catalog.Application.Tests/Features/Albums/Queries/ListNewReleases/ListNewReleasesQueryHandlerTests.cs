using FluentAssertions;
using Moq;
using SpotifyClone.Catalog.Application.Abstractions.Data;
using SpotifyClone.Catalog.Application.Features.Albums.Queries;
using SpotifyClone.Catalog.Application.Features.Albums.Queries.ListNewReleases;
using SpotifyClone.Shared.BuildingBlocks.Application.Pagination;
using SpotifyClone.Shared.BuildingBlocks.Application.Results;

namespace SpotifyClone.Catalog.Application.Tests.Features.Albums.Queries.ListNewReleases;

public sealed class ListNewReleasesQueryHandlerTests
{
    private readonly Mock<IAlbumReadService> _albumReadService = new();

    private readonly ListNewReleasesQueryHandler _handler;

    public ListNewReleasesQueryHandlerTests()
        => _handler = new ListNewReleasesQueryHandler(_albumReadService.Object);

    [Fact]
    public async Task Handle_Should_ReturnWhatTheArtistsReleasedLately()
    {
        // Arrange
        Guid[] artistIds = [Guid.NewGuid(), Guid.NewGuid()];
        var pagination = new PaginationParams { PageSize = 20 };
        var albums = new PagedList<AlbumSummary>([], count: 0, page: 1, pageSize: 20);
        DateTimeOffset since = default;

        _albumReadService
            .Setup(x => x.ListReleasedSinceAsync(
                artistIds, It.IsAny<DateTimeOffset>(), pagination, It.IsAny<CancellationToken>()))
            .Callback((IReadOnlyCollection<Guid> _, DateTimeOffset from, PaginationParams _, CancellationToken _)
                => since = from)
            .ReturnsAsync(albums);

        // Act
        Result<AlbumList> result = await _handler.Handle(
            new ListNewReleasesQuery(artistIds, pagination), CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Albums.Should().BeSameAs(albums);
        since.Should().BeCloseTo(DateTimeOffset.UtcNow.AddDays(-90), TimeSpan.FromMinutes(1));
    }

    [Fact]
    public async Task Handle_Should_ReturnNothing_When_ThereAreNoArtists()
    {
        // Act
        Result<AlbumList> result = await _handler.Handle(
            new ListNewReleasesQuery([], new PaginationParams()), CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Albums.Items.Should().BeEmpty();

        _albumReadService.VerifyNoOtherCalls();
    }
}
