using FluentAssertions;
using Moq;
using SpotifyClone.Library.Application.Abstractions.Data;
using SpotifyClone.Library.Application.Errors;
using SpotifyClone.Library.Application.Features.SavedPlaylists.Queries;
using SpotifyClone.Library.Application.Features.SavedPlaylists.Queries.List;
using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Primitives;
using SpotifyClone.Shared.BuildingBlocks.Application.Pagination;
using SpotifyClone.Shared.BuildingBlocks.Application.Results;
using SpotifyClone.Shared.Kernel.IDs;

namespace SpotifyClone.Library.Application.Tests.Features.SavedPlaylists.Queries.List;

public sealed class ListSavedPlaylistsQueryHandlerTests
{
    private readonly Mock<ISavedPlaylistReadService> _savedPlaylistReadService = new();
    private readonly Mock<ICurrentUser> _currentUser = new();

    private readonly ListSavedPlaylistsQueryHandler _handler;

    public ListSavedPlaylistsQueryHandlerTests()
        => _handler = new ListSavedPlaylistsQueryHandler(
            _savedPlaylistReadService.Object,
            _currentUser.Object);

    [Fact]
    public async Task Handle_Should_ReturnSavedPlaylistsOfCurrentUser()
    {
        // Arrange
        var userId = UserId.New();
        var pagination = new PaginationParams { Page = 2, PageSize = 20 };
        var savedPlaylists = new PagedList<SavedPlaylistSummary>(
            [new SavedPlaylistSummary(Guid.NewGuid(), DateTimeOffset.UtcNow)], count: 21, page: 2, pageSize: 20);

        _currentUser.SetupGet(x => x.IsAuthenticated)
            .Returns(true);
        _currentUser.SetupGet(x => x.Id)
            .Returns(userId.Value);
        _savedPlaylistReadService
            .Setup(x => x.ListAsync(userId, pagination, It.IsAny<CancellationToken>()))
            .ReturnsAsync(savedPlaylists);

        // Act
        Result<SavedPlaylistList> result = await _handler.Handle(
            new ListSavedPlaylistsQuery(pagination), CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.SavedPlaylists.Should().BeSameAs(savedPlaylists);
    }

    [Fact]
    public async Task Handle_Should_ReturnFailure_When_UserIsNotAuthenticated()
    {
        // Act
        Result<SavedPlaylistList> result = await _handler.Handle(
            new ListSavedPlaylistsQuery(new PaginationParams()), CancellationToken.None);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Errors.Should().ContainSingle(e => e == LibraryErrors.NotLoggedIn);

        _savedPlaylistReadService.VerifyNoOtherCalls();
    }
}
