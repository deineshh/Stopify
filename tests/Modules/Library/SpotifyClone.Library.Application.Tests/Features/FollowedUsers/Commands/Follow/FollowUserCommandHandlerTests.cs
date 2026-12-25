using FluentAssertions;
using Moq;
using SpotifyClone.Library.Application.Abstractions;
using SpotifyClone.Library.Application.Errors;
using SpotifyClone.Library.Application.Features.FollowedUsers.Commands.Follow;
using SpotifyClone.Library.Domain.Aggregates.FollowedUsers;
using SpotifyClone.Library.Domain.Aggregates.FollowedUsers.ValueObjects;
using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Primitives;
using SpotifyClone.Shared.BuildingBlocks.Application.Results;
using SpotifyClone.Shared.Kernel.IDs;

namespace SpotifyClone.Library.Application.Tests.Features.FollowedUsers.Commands.Follow;

public sealed class FollowUserCommandHandlerTests
{
    private readonly Mock<ILibraryUnitOfWork> _unit = new();
    private readonly Mock<IFollowedUserRepository> _followedUsers = new();
    private readonly Mock<ICurrentUser> _currentUser = new();

    private readonly UserId _userId = UserId.New();
    private readonly UserId _targetUserId = UserId.New();

    private readonly FollowUserCommandHandler _handler;

    public FollowUserCommandHandlerTests()
    {
        _unit.SetupGet(x => x.FollowedUsers)
            .Returns(_followedUsers.Object);

        _currentUser.SetupGet(x => x.IsAuthenticated)
            .Returns(true);
        _currentUser.SetupGet(x => x.Id)
            .Returns(_userId.Value);

        _handler = new FollowUserCommandHandler(_unit.Object, _currentUser.Object);
    }

    [Fact]
    public async Task Handle_Should_FollowUser_When_TheyAreNotFollowedYet()
    {
        // Arrange
        var command = new FollowUserCommand(_targetUserId.Value);

        // Act
        Result<FollowUserCommandResult> result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();

        _followedUsers.Verify(
            x => x.AddAsync(
                It.Is<FollowedUser>(f => f.UserId == _userId && f.TargetUserId == _targetUserId),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Handle_Should_ReturnSuccess_And_AddNothing_When_UserIsAlreadyFollowed()
    {
        // Arrange
        _followedUsers
            .Setup(x => x.GetAsync(_userId, _targetUserId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(FollowedUser.Create(FollowedUserId.New(), _userId, _targetUserId));

        var command = new FollowUserCommand(_targetUserId.Value);

        // Act
        Result<FollowUserCommandResult> result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();

        _followedUsers.Verify(
            x => x.AddAsync(It.IsAny<FollowedUser>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task Handle_Should_ReturnFailure_When_UsersFollowThemselves()
    {
        // Arrange
        var command = new FollowUserCommand(_userId.Value);

        // Act
        Result<FollowUserCommandResult> result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Errors.Should().ContainSingle(e => e == LibraryErrors.CannotFollowYourself);

        _followedUsers.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Handle_Should_ReturnFailure_When_UserIsNotAuthenticated()
    {
        // Arrange
        _currentUser.SetupGet(x => x.IsAuthenticated)
            .Returns(false);

        var command = new FollowUserCommand(_targetUserId.Value);

        // Act
        Result<FollowUserCommandResult> result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Errors.Should().ContainSingle(e => e == LibraryErrors.NotLoggedIn);

        _followedUsers.VerifyNoOtherCalls();
    }
}
