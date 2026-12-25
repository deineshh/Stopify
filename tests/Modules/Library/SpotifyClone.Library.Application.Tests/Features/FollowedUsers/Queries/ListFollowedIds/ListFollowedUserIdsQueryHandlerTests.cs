using FluentAssertions;
using Moq;
using SpotifyClone.Library.Application.Abstractions.Data;
using SpotifyClone.Library.Application.Errors;
using SpotifyClone.Library.Application.Features.FollowedUsers.Queries;
using SpotifyClone.Library.Application.Features.FollowedUsers.Queries.ListFollowedIds;
using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Primitives;
using SpotifyClone.Shared.BuildingBlocks.Application.Results;
using SpotifyClone.Shared.Kernel.IDs;

namespace SpotifyClone.Library.Application.Tests.Features.FollowedUsers.Queries.ListFollowedIds;

public sealed class ListFollowedUserIdsQueryHandlerTests
{
    private readonly Mock<IFollowedUserReadService> _followedUserReadService = new();
    private readonly Mock<ICurrentUser> _currentUser = new();

    private readonly ListFollowedUserIdsQueryHandler _handler;

    public ListFollowedUserIdsQueryHandlerTests()
        => _handler = new ListFollowedUserIdsQueryHandler(
            _followedUserReadService.Object,
            _currentUser.Object);

    [Fact]
    public async Task Handle_Should_ReturnEverybodyFollowedByCurrentUser()
    {
        // Arrange
        var userId = UserId.New();
        Guid[] followedIds = [Guid.NewGuid(), Guid.NewGuid()];

        _currentUser.SetupGet(x => x.IsAuthenticated)
            .Returns(true);
        _currentUser.SetupGet(x => x.Id)
            .Returns(userId.Value);
        _followedUserReadService
            .Setup(x => x.ListFollowedIdsAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(followedIds);

        // Act
        Result<FollowedUserIds> result = await _handler.Handle(
            new ListFollowedUserIdsQuery(), CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.UserIds.Should().Equal(followedIds);
    }

    [Fact]
    public async Task Handle_Should_ReturnFailure_When_UserIsNotAuthenticated()
    {
        // Act
        Result<FollowedUserIds> result = await _handler.Handle(
            new ListFollowedUserIdsQuery(), CancellationToken.None);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Errors.Should().ContainSingle(e => e == LibraryErrors.NotLoggedIn);

        _followedUserReadService.VerifyNoOtherCalls();
    }
}
