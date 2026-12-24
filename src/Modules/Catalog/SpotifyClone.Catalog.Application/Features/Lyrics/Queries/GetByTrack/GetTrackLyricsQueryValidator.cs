using FluentValidation;

namespace SpotifyClone.Catalog.Application.Features.Lyrics.Queries.GetByTrack;

public sealed class GetTrackLyricsQueryValidator
    : AbstractValidator<GetTrackLyricsQuery>
{
    public GetTrackLyricsQueryValidator()
        => RuleFor(x => x.TrackId)
            .NotNull().WithMessage("Track ID is required.")
            .NotEqual(Guid.Empty).WithMessage("Track ID is required.");
}
