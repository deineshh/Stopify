using FluentValidation;

namespace SpotifyClone.Catalog.Application.Features.Lyrics.Queries.Suggest;

public sealed class SuggestTrackLyricsQueryValidator
    : AbstractValidator<SuggestTrackLyricsQuery>
{
    public SuggestTrackLyricsQueryValidator()
        => RuleFor(x => x.TrackId)
            .NotNull().WithMessage("Track ID is required.")
            .NotEqual(Guid.Empty).WithMessage("Track ID is required.");
}
