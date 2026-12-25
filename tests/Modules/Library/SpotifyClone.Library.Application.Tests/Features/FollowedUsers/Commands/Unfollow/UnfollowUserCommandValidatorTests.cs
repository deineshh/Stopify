using FluentValidation.TestHelper;
using SpotifyClone.Library.Application.Features.FollowedUsers.Commands.Unfollow;

namespace SpotifyClone.Library.Application.Tests.Features.FollowedUsers.Commands.Unfollow;

public sealed class UnfollowUserCommandValidatorTests
{
    [Fact]
    public void Validate_Should_NotHaveAnyValidationErrors_When_DataIsValid()
    {
        // Arrange
        var validator = new UnfollowUserCommandValidator();

        // Act
        TestValidationResult<UnfollowUserCommand> result = validator.TestValidate(
            new UnfollowUserCommand(Guid.NewGuid()));

        // Assert
        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void UserId_Should_NotBeEmpty()
    {
        // Arrange
        var validator = new UnfollowUserCommandValidator();

        // Act
        TestValidationResult<UnfollowUserCommand> result = validator.TestValidate(
            new UnfollowUserCommand(Guid.Empty));

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.UserId);
    }
}
