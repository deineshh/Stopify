using FluentValidation.TestHelper;
using SpotifyClone.Library.Application.Features.SavedAlbums.Commands.Remove;

namespace SpotifyClone.Library.Application.Tests.Features.SavedAlbums.Commands.Remove;

public sealed class RemoveSavedAlbumCommandValidatorTests
{
    [Fact]
    public void Validate_Should_NotHaveAnyValidationErrors_When_DataIsValid()
    {
        // Arrange
        var validator = new RemoveSavedAlbumCommandValidator();

        // Act
        TestValidationResult<RemoveSavedAlbumCommand> result = validator.TestValidate(
            new RemoveSavedAlbumCommand(Guid.NewGuid()));

        // Assert
        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void AlbumId_Should_NotBeEmpty()
    {
        // Arrange
        var validator = new RemoveSavedAlbumCommandValidator();

        // Act
        TestValidationResult<RemoveSavedAlbumCommand> result = validator.TestValidate(
            new RemoveSavedAlbumCommand(Guid.Empty));

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.AlbumId);
    }
}
