using FluentAssertions;
using Moq;
using SpotifyClone.Library.Application.Abstractions.Data;
using SpotifyClone.Library.Application.Errors;
using SpotifyClone.Library.Application.Features.FollowedArtists.Queries;
using SpotifyClone.Library.Application.Features.FollowedArtists.Queries.List;
using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Primitives;
using SpotifyClone.Shared.BuildingBlocks.Application.Pagination;
using SpotifyClone.Shared.BuildingBlocks.Application.Results;
using SpotifyClone.Shared.Kernel.IDs;

namespace SpotifyClone.Library.Application.Tests.Features.FollowedArtists.Queries.List;

public sealed class ListFollowedArtistsQueryHandlerTests
{
    private readonly Mock<IFollowedArtistReadService> _followedArtistReadService = new();
    private readonly Mock<ICurrentUser> _currentUser = new();

    private readonly ListFollowedArtistsQueryHandler _handler;

    public ListFollowedArtistsQueryHandlerTests()
        => _handler = new ListFollowedArtistsQueryHandler(
            _followedArtistReadService.Object,
            _currentUser.Object);

    [Fact]
    public async Task Handle_Should_ReturnArtistsFollowedByCurrentUser()
    {
        // Arrange
        var userId = UserId.New();
        var pagination = new PaginationParams { Page = 2, PageSize = 20 };
        var followedArtists = new PagedList<FollowedArtistSummary>(
            [new FollowedArtistSummary(Guid.NewGuid(), DateTimeOffset.UtcNow)], count: 21, page: 2, pageSize: 20);

        _currentUser.SetupGet(x => x.IsAuthenticated)
            .Returns(true);
        _currentUser.SetupGet(x => x.Id)
            .Returns(userId.Value);
        _followedArtistReadService
            .Setup(x => x.ListAsync(userId, pagination, It.IsAny<CancellationToken>()))
            .ReturnsAsync(followedArtists);

        // Act
        Result<FollowedArtistList> result = await _handler.Handle(
            new ListFollowedArtistsQuery(pagination), CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.FollowedArtists.Should().BeSameAs(followedArtists);
    }

    [Fact]
    public async Task Handle_Should_ReturnFailure_When_UserIsNotAuthenticated()
    {
        // Act
        Result<FollowedArtistList> result = await _handler.Handle(
            new ListFollowedArtistsQuery(new PaginationParams()), CancellationToken.None);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Errors.Should().ContainSingle(e => e == LibraryErrors.NotLoggedIn);

        _followedArtistReadService.VerifyNoOtherCalls();
    }
}
