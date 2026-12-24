using FluentValidation.TestHelper;
using SpotifyClone.Catalog.Application.Features.Lyrics.Commands.Update;
using SpotifyClone.Catalog.Application.Models;
using SpotifyClone.Catalog.Domain.Aggregates.Lyrics.Rules;
using SpotifyClone.Catalog.Domain.Aggregates.Lyrics.ValueObjects;

namespace SpotifyClone.Catalog.Application.Tests.Features.Lyrics.Commands.Update;

public sealed class UpdateTrackLyricsCommandValidatorTests
{
    private readonly UpdateTrackLyricsCommandValidator _validator = new();

    [Fact]
    public void Validate_Should_NotHaveAnyValidationErrors_When_DataIsValid()
    {
        // Act
        TestValidationResult<UpdateTrackLyricsCommand> result = _validator.TestValidate(
            new UpdateTrackLyricsCommand(
                Guid.NewGuid(), [new("", 0), new(new string('a', LyricsLine.MaxLength), 1000)]));

        // Assert
        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void TrackId_Should_NotBeEmpty()
    {
        // Act
        TestValidationResult<UpdateTrackLyricsCommand> result = _validator.TestValidate(
            new UpdateTrackLyricsCommand(Guid.Empty, [new("A line", null)]));

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.TrackId);
    }

    [Fact]
    public void Lines_Should_NotBeNull()
    {
        // Act
        TestValidationResult<UpdateTrackLyricsCommand> result = _validator.TestValidate(
            new UpdateTrackLyricsCommand(Guid.NewGuid(), null!));

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.Lines);
    }

    [Fact]
    public void Lines_Should_NotBeEmpty()
    {
        // Act
        TestValidationResult<UpdateTrackLyricsCommand> result = _validator.TestValidate(
            new UpdateTrackLyricsCommand(Guid.NewGuid(), []));

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.Lines);
    }

    [Fact]
    public void Lines_Should_NotExceedMaxCount()
    {
        // Act
        TestValidationResult<UpdateTrackLyricsCommand> result = _validator.TestValidate(
            new UpdateTrackLyricsCommand(
                Guid.NewGuid(),
                Enumerable.Repeat(new LyricsLineDetails("A line", null), LyricsLinesRules.MaxCount + 1)));

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.Lines);
    }

    [Fact]
    public void Lines_Should_NotContainMissingLinesOrTexts()
    {
        // Act
        TestValidationResult<UpdateTrackLyricsCommand> result = _validator.TestValidate(
            new UpdateTrackLyricsCommand(Guid.NewGuid(), [null!, new(null!, null)]));

        // Assert
        result.ShouldHaveValidationErrorFor("Lines[0]");
        result.ShouldHaveValidationErrorFor("Lines[1]");
    }

    [Fact]
    public void Lines_Should_NotExceedMaxLength()
    {
        // Act
        TestValidationResult<UpdateTrackLyricsCommand> result = _validator.TestValidate(
            new UpdateTrackLyricsCommand(
                Guid.NewGuid(), [new(new string('a', LyricsLine.MaxLength + 1), null)]));

        // Assert
        result.ShouldHaveValidationErrorFor("Lines[0]");
    }
}
