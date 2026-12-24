using FluentValidation;

namespace SpotifyClone.Catalog.Application.Features.Tracks.Queries.ListSimilar;

public sealed class ListSimilarTracksQueryValidator
    : AbstractValidator<ListSimilarTracksQuery>
{
    public ListSimilarTracksQueryValidator()
    {
        RuleFor(x => x.TrackId)
            .NotEmpty().WithMessage("Track ID is required.");

        RuleFor(x => x.Limit)
            .GreaterThan(0).WithMessage("Limit must be greater than zero.");
    }
}
