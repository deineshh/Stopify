using FluentAssertions;
using Moq;
using SpotifyClone.Library.Application.Abstractions.Data;
using SpotifyClone.Library.Application.Features.FollowedUsers.Queries;
using SpotifyClone.Library.Application.Features.FollowedUsers.Queries.ListFollowed;
using SpotifyClone.Shared.BuildingBlocks.Application.Pagination;
using SpotifyClone.Shared.BuildingBlocks.Application.Results;
using SpotifyClone.Shared.Kernel.IDs;

namespace SpotifyClone.Library.Application.Tests.Features.FollowedUsers.Queries.ListFollowed;

public sealed class ListFollowedUsersQueryHandlerTests
{
    private readonly Mock<IFollowedUserReadService> _followedUserReadService = new();

    private readonly ListFollowedUsersQueryHandler _handler;

    public ListFollowedUsersQueryHandlerTests()
        => _handler = new ListFollowedUsersQueryHandler(_followedUserReadService.Object);

    [Fact]
    public async Task Handle_Should_ReturnUsersFollowedByTheUser()
    {
        // Arrange
        var userId = UserId.New();
        var pagination = new PaginationParams { Page = 2, PageSize = 20 };
        var users = new PagedList<FollowedUserSummary>(
            [new FollowedUserSummary(Guid.NewGuid(), DateTimeOffset.UtcNow)], count: 21, page: 2, pageSize: 20);

        _followedUserReadService
            .Setup(x => x.ListFollowedAsync(userId, pagination, It.IsAny<CancellationToken>()))
            .ReturnsAsync(users);

        // Act
        Result<FollowedUserList> result = await _handler.Handle(
            new ListFollowedUsersQuery(userId.Value, pagination), CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Users.Should().BeSameAs(users);
    }
}
