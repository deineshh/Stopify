using FluentValidation.TestHelper;
using SpotifyClone.Library.Application.Features.SavedPlaylists.Commands.Save;

namespace SpotifyClone.Library.Application.Tests.Features.SavedPlaylists.Commands.Save;

public sealed class SavePlaylistCommandValidatorTests
{
    [Fact]
    public void Validate_Should_NotHaveAnyValidationErrors_When_DataIsValid()
    {
        // Arrange
        var validator = new SavePlaylistCommandValidator();

        // Act
        TestValidationResult<SavePlaylistCommand> result = validator.TestValidate(
            new SavePlaylistCommand(Guid.NewGuid()));

        // Assert
        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void PlaylistId_Should_NotBeEmpty()
    {
        // Arrange
        var validator = new SavePlaylistCommandValidator();

        // Act
        TestValidationResult<SavePlaylistCommand> result = validator.TestValidate(
            new SavePlaylistCommand(Guid.Empty));

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.PlaylistId);
    }
}
