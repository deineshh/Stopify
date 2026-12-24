using FluentValidation.TestHelper;
using SpotifyClone.Catalog.Application.Features.Lyrics.Commands.Delete;

namespace SpotifyClone.Catalog.Application.Tests.Features.Lyrics.Commands.Delete;

public sealed class DeleteTrackLyricsCommandValidatorTests
{
    [Fact]
    public void Validate_Should_NotHaveAnyValidationErrors_When_DataIsValid()
    {
        // Arrange
        var validator = new DeleteTrackLyricsCommandValidator();

        // Act
        TestValidationResult<DeleteTrackLyricsCommand> result = validator.TestValidate(
            new DeleteTrackLyricsCommand(Guid.NewGuid()));

        // Assert
        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void TrackId_Should_NotBeEmpty()
    {
        // Arrange
        var validator = new DeleteTrackLyricsCommandValidator();

        // Act
        TestValidationResult<DeleteTrackLyricsCommand> result = validator.TestValidate(
            new DeleteTrackLyricsCommand(Guid.Empty));

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.TrackId);
    }
}
