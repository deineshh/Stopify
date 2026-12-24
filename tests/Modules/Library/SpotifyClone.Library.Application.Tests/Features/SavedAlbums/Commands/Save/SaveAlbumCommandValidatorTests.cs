using FluentValidation.TestHelper;
using SpotifyClone.Library.Application.Features.SavedAlbums.Commands.Save;

namespace SpotifyClone.Library.Application.Tests.Features.SavedAlbums.Commands.Save;

public sealed class SaveAlbumCommandValidatorTests
{
    [Fact]
    public void Validate_Should_NotHaveAnyValidationErrors_When_DataIsValid()
    {
        // Arrange
        var validator = new SaveAlbumCommandValidator();

        // Act
        TestValidationResult<SaveAlbumCommand> result = validator.TestValidate(
            new SaveAlbumCommand(Guid.NewGuid()));

        // Assert
        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void AlbumId_Should_NotBeEmpty()
    {
        // Arrange
        var validator = new SaveAlbumCommandValidator();

        // Act
        TestValidationResult<SaveAlbumCommand> result = validator.TestValidate(
            new SaveAlbumCommand(Guid.Empty));

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.AlbumId);
    }
}
