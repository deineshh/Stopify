using FluentAssertions;
using SpotifyClone.Library.Domain.Aggregates.FollowedUsers;
using SpotifyClone.Library.Domain.Aggregates.FollowedUsers.ValueObjects;
using SpotifyClone.Shared.Kernel.IDs;

namespace SpotifyClone.Library.Domain.Tests.Aggregates.FollowedUsers;

public sealed class FollowedUserTests
{
    [Fact]
    public void Create_Should_CreateFollowedUser_When_ParametersAreValid()
    {
        // Arrange
        var id = FollowedUserId.New();
        var userId = UserId.New();
        var targetUserId = UserId.New();

        // Act
        var followedUser = FollowedUser.Create(id, userId, targetUserId);

        // Assert
        followedUser.Id.Should().Be(id);
        followedUser.UserId.Should().Be(userId);
        followedUser.TargetUserId.Should().Be(targetUserId);
        followedUser.CreatedAtUtc.Should().BeCloseTo(DateTimeOffset.UtcNow, TimeSpan.FromMinutes(1));
    }

    [Fact]
    public void Create_Should_ThrowException_When_IdIsNull()
    {
        // Act
        Action act = () => FollowedUser.Create(null!, UserId.New(), UserId.New());

        // Assert
        act.Should().Throw<ArgumentNullException>();
    }

    [Fact]
    public void Create_Should_ThrowException_When_AUserIsNull()
    {
        // Act
        Action withoutUser = () => FollowedUser.Create(FollowedUserId.New(), null!, UserId.New());
        Action withoutTarget = () => FollowedUser.Create(FollowedUserId.New(), UserId.New(), null!);

        // Assert
        withoutUser.Should().Throw<ArgumentNullException>();
        withoutTarget.Should().Throw<ArgumentNullException>();
    }
}
