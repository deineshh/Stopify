using FluentValidation.TestHelper;
using SpotifyClone.Library.Application.Features.FollowedArtists.Commands.Follow;

namespace SpotifyClone.Library.Application.Tests.Features.FollowedArtists.Commands.Follow;

public sealed class FollowArtistCommandValidatorTests
{
    [Fact]
    public void Validate_Should_NotHaveAnyValidationErrors_When_DataIsValid()
    {
        // Arrange
        var validator = new FollowArtistCommandValidator();

        // Act
        TestValidationResult<FollowArtistCommand> result = validator.TestValidate(
            new FollowArtistCommand(Guid.NewGuid()));

        // Assert
        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void ArtistId_Should_NotBeEmpty()
    {
        // Arrange
        var validator = new FollowArtistCommandValidator();

        // Act
        TestValidationResult<FollowArtistCommand> result = validator.TestValidate(
            new FollowArtistCommand(Guid.Empty));

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.ArtistId);
    }
}
