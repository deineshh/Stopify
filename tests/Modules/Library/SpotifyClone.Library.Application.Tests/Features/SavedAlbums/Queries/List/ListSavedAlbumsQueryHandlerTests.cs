using FluentAssertions;
using Moq;
using SpotifyClone.Library.Application.Abstractions.Data;
using SpotifyClone.Library.Application.Errors;
using SpotifyClone.Library.Application.Features.SavedAlbums.Queries;
using SpotifyClone.Library.Application.Features.SavedAlbums.Queries.List;
using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Primitives;
using SpotifyClone.Shared.BuildingBlocks.Application.Pagination;
using SpotifyClone.Shared.BuildingBlocks.Application.Results;
using SpotifyClone.Shared.Kernel.IDs;

namespace SpotifyClone.Library.Application.Tests.Features.SavedAlbums.Queries.List;

public sealed class ListSavedAlbumsQueryHandlerTests
{
    private readonly Mock<ISavedAlbumReadService> _savedAlbumReadService = new();
    private readonly Mock<ICurrentUser> _currentUser = new();

    private readonly ListSavedAlbumsQueryHandler _handler;

    public ListSavedAlbumsQueryHandlerTests()
        => _handler = new ListSavedAlbumsQueryHandler(
            _savedAlbumReadService.Object,
            _currentUser.Object);

    [Fact]
    public async Task Handle_Should_ReturnSavedAlbumsOfCurrentUser()
    {
        // Arrange
        var userId = UserId.New();
        var pagination = new PaginationParams { Page = 2, PageSize = 20 };
        var savedAlbums = new PagedList<SavedAlbumSummary>(
            [new SavedAlbumSummary(Guid.NewGuid(), DateTimeOffset.UtcNow)], count: 21, page: 2, pageSize: 20);

        _currentUser.SetupGet(x => x.IsAuthenticated)
            .Returns(true);
        _currentUser.SetupGet(x => x.Id)
            .Returns(userId.Value);
        _savedAlbumReadService
            .Setup(x => x.ListAsync(userId, pagination, It.IsAny<CancellationToken>()))
            .ReturnsAsync(savedAlbums);

        // Act
        Result<SavedAlbumList> result = await _handler.Handle(
            new ListSavedAlbumsQuery(pagination), CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.SavedAlbums.Should().BeSameAs(savedAlbums);
    }

    [Fact]
    public async Task Handle_Should_ReturnFailure_When_UserIsNotAuthenticated()
    {
        // Act
        Result<SavedAlbumList> result = await _handler.Handle(
            new ListSavedAlbumsQuery(new PaginationParams()), CancellationToken.None);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Errors.Should().ContainSingle(e => e == LibraryErrors.NotLoggedIn);

        _savedAlbumReadService.VerifyNoOtherCalls();
    }
}
