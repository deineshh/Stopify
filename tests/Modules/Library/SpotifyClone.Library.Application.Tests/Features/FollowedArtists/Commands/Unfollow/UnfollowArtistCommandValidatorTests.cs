using FluentValidation.TestHelper;
using SpotifyClone.Library.Application.Features.FollowedArtists.Commands.Unfollow;

namespace SpotifyClone.Library.Application.Tests.Features.FollowedArtists.Commands.Unfollow;

public sealed class UnfollowArtistCommandValidatorTests
{
    [Fact]
    public void Validate_Should_NotHaveAnyValidationErrors_When_DataIsValid()
    {
        // Arrange
        var validator = new UnfollowArtistCommandValidator();

        // Act
        TestValidationResult<UnfollowArtistCommand> result = validator.TestValidate(
            new UnfollowArtistCommand(Guid.NewGuid()));

        // Assert
        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void ArtistId_Should_NotBeEmpty()
    {
        // Arrange
        var validator = new UnfollowArtistCommandValidator();

        // Act
        TestValidationResult<UnfollowArtistCommand> result = validator.TestValidate(
            new UnfollowArtistCommand(Guid.Empty));

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.ArtistId);
    }
}
