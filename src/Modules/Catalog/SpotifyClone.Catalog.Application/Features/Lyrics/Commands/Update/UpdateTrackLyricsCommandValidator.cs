using FluentValidation;
using SpotifyClone.Catalog.Domain.Aggregates.Lyrics.Rules;
using SpotifyClone.Catalog.Domain.Aggregates.Lyrics.ValueObjects;

namespace SpotifyClone.Catalog.Application.Features.Lyrics.Commands.Update;

public sealed class UpdateTrackLyricsCommandValidator
    : AbstractValidator<UpdateTrackLyricsCommand>
{
    public UpdateTrackLyricsCommandValidator()
    {
        RuleFor(x => x.TrackId)
            .NotNull().WithMessage("Track ID is required.")
            .NotEqual(Guid.Empty).WithMessage("Track ID is required.");

        RuleFor(x => x.Lines)
            .NotNull().WithMessage("Lines are required.")
            .NotEmpty().WithMessage("Lines are required.")
            .Must(lines => lines is null || lines.Count() <= LyricsLinesRules.MaxCount)
            .WithMessage($"Lyrics can have at most {LyricsLinesRules.MaxCount} lines.");

        RuleForEach(x => x.Lines)
            .Must(line => line?.Text is not null).WithMessage("Every line needs a text (which can be empty).")
            .Must(line => line?.Text is null || line.Text.Trim().Length <= LyricsLine.MaxLength)
            .WithMessage($"Lines can be at most {LyricsLine.MaxLength} characters long.");
    }
}
