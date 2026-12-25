using FluentAssertions;
using Moq;
using SpotifyClone.Library.Application.Abstractions;
using SpotifyClone.Library.Application.Errors;
using SpotifyClone.Library.Application.Features.FollowedUsers.Commands.Unfollow;
using SpotifyClone.Library.Domain.Aggregates.FollowedUsers;
using SpotifyClone.Library.Domain.Aggregates.FollowedUsers.ValueObjects;
using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Primitives;
using SpotifyClone.Shared.BuildingBlocks.Application.Results;
using SpotifyClone.Shared.Kernel.IDs;

namespace SpotifyClone.Library.Application.Tests.Features.FollowedUsers.Commands.Unfollow;

public sealed class UnfollowUserCommandHandlerTests
{
    private readonly Mock<ILibraryUnitOfWork> _unit = new();
    private readonly Mock<IFollowedUserRepository> _followedUsers = new();
    private readonly Mock<ICurrentUser> _currentUser = new();

    private readonly UserId _userId = UserId.New();
    private readonly UserId _targetUserId = UserId.New();

    private readonly UnfollowUserCommandHandler _handler;

    public UnfollowUserCommandHandlerTests()
    {
        _unit.SetupGet(x => x.FollowedUsers)
            .Returns(_followedUsers.Object);

        _currentUser.SetupGet(x => x.IsAuthenticated)
            .Returns(true);
        _currentUser.SetupGet(x => x.Id)
            .Returns(_userId.Value);

        _handler = new UnfollowUserCommandHandler(_unit.Object, _currentUser.Object);
    }

    [Fact]
    public async Task Handle_Should_UnfollowUser()
    {
        // Arrange
        var followedUser = FollowedUser.Create(FollowedUserId.New(), _userId, _targetUserId);
        _followedUsers
            .Setup(x => x.GetAsync(_userId, _targetUserId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(followedUser);

        // Act
        Result<UnfollowUserCommandResult> result = await _handler.Handle(
            new UnfollowUserCommand(_targetUserId.Value), CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();

        _followedUsers.Verify(
            x => x.DeleteAsync(followedUser, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Handle_Should_ReturnSuccess_When_UserIsNotFollowed()
    {
        // Act
        Result<UnfollowUserCommandResult> result = await _handler.Handle(
            new UnfollowUserCommand(_targetUserId.Value), CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();

        _followedUsers.Verify(
            x => x.DeleteAsync(It.IsAny<FollowedUser>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task Handle_Should_ReturnFailure_When_UserIsNotAuthenticated()
    {
        // Arrange
        _currentUser.SetupGet(x => x.IsAuthenticated)
            .Returns(false);

        // Act
        Result<UnfollowUserCommandResult> result = await _handler.Handle(
            new UnfollowUserCommand(_targetUserId.Value), CancellationToken.None);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Errors.Should().ContainSingle(e => e == LibraryErrors.NotLoggedIn);

        _followedUsers.VerifyNoOtherCalls();
    }
}
