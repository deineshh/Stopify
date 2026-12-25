using FluentAssertions;
using Moq;
using SpotifyClone.Library.Application.Abstractions.Data;
using SpotifyClone.Library.Application.Features.FollowedUsers.Queries;
using SpotifyClone.Library.Application.Features.FollowedUsers.Queries.ListFollowers;
using SpotifyClone.Shared.BuildingBlocks.Application.Pagination;
using SpotifyClone.Shared.BuildingBlocks.Application.Results;
using SpotifyClone.Shared.Kernel.IDs;

namespace SpotifyClone.Library.Application.Tests.Features.FollowedUsers.Queries.ListFollowers;

public sealed class ListFollowersQueryHandlerTests
{
    private readonly Mock<IFollowedUserReadService> _followedUserReadService = new();

    private readonly ListFollowersQueryHandler _handler;

    public ListFollowersQueryHandlerTests()
        => _handler = new ListFollowersQueryHandler(_followedUserReadService.Object);

    [Fact]
    public async Task Handle_Should_ReturnFollowersOfTheUser()
    {
        // Arrange
        var userId = UserId.New();
        var pagination = new PaginationParams { Page = 2, PageSize = 20 };
        var users = new PagedList<FollowedUserSummary>(
            [new FollowedUserSummary(Guid.NewGuid(), DateTimeOffset.UtcNow)], count: 21, page: 2, pageSize: 20);

        _followedUserReadService
            .Setup(x => x.ListFollowersAsync(userId, pagination, It.IsAny<CancellationToken>()))
            .ReturnsAsync(users);

        // Act
        Result<FollowedUserList> result = await _handler.Handle(
            new ListFollowersQuery(userId.Value, pagination), CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Users.Should().BeSameAs(users);
    }
}
