using FluentValidation;

namespace SpotifyClone.Catalog.Application.Features.Lyrics.Commands.Find;

public sealed class FindTrackLyricsCommandValidator
    : AbstractValidator<FindTrackLyricsCommand>
{
    public FindTrackLyricsCommandValidator()
        => RuleFor(x => x.TrackId)
            .NotNull().WithMessage("Track ID is required.")
            .NotEqual(Guid.Empty).WithMessage("Track ID is required.");
}
