using FluentValidation.TestHelper;
using SpotifyClone.Library.Application.Features.FollowedUsers.Commands.Follow;

namespace SpotifyClone.Library.Application.Tests.Features.FollowedUsers.Commands.Follow;

public sealed class FollowUserCommandValidatorTests
{
    [Fact]
    public void Validate_Should_NotHaveAnyValidationErrors_When_DataIsValid()
    {
        // Arrange
        var validator = new FollowUserCommandValidator();

        // Act
        TestValidationResult<FollowUserCommand> result = validator.TestValidate(
            new FollowUserCommand(Guid.NewGuid()));

        // Assert
        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void UserId_Should_NotBeEmpty()
    {
        // Arrange
        var validator = new FollowUserCommandValidator();

        // Act
        TestValidationResult<FollowUserCommand> result = validator.TestValidate(
            new FollowUserCommand(Guid.Empty));

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.UserId);
    }
}
