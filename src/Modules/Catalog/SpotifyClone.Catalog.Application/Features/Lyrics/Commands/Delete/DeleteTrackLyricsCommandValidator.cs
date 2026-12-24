using FluentValidation;

namespace SpotifyClone.Catalog.Application.Features.Lyrics.Commands.Delete;

public sealed class DeleteTrackLyricsCommandValidator
    : AbstractValidator<DeleteTrackLyricsCommand>
{
    public DeleteTrackLyricsCommandValidator()
        => RuleFor(x => x.TrackId)
            .NotNull().WithMessage("Track ID is required.")
            .NotEqual(Guid.Empty).WithMessage("Track ID is required.");
}
