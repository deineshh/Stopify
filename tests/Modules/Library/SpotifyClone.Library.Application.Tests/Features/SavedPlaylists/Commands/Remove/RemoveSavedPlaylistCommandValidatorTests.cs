using FluentValidation.TestHelper;
using SpotifyClone.Library.Application.Features.SavedPlaylists.Commands.Remove;

namespace SpotifyClone.Library.Application.Tests.Features.SavedPlaylists.Commands.Remove;

public sealed class RemoveSavedPlaylistCommandValidatorTests
{
    [Fact]
    public void Validate_Should_NotHaveAnyValidationErrors_When_DataIsValid()
    {
        // Arrange
        var validator = new RemoveSavedPlaylistCommandValidator();

        // Act
        TestValidationResult<RemoveSavedPlaylistCommand> result = validator.TestValidate(
            new RemoveSavedPlaylistCommand(Guid.NewGuid()));

        // Assert
        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void PlaylistId_Should_NotBeEmpty()
    {
        // Arrange
        var validator = new RemoveSavedPlaylistCommandValidator();

        // Act
        TestValidationResult<RemoveSavedPlaylistCommand> result = validator.TestValidate(
            new RemoveSavedPlaylistCommand(Guid.Empty));

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.PlaylistId);
    }
}
