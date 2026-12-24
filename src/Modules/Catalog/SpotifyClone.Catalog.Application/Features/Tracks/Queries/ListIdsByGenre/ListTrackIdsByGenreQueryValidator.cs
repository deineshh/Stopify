using FluentValidation;

namespace SpotifyClone.Catalog.Application.Features.Tracks.Queries.ListIdsByGenre;

public sealed class ListTrackIdsByGenreQueryValidator
    : AbstractValidator<ListTrackIdsByGenreQuery>
{
    public ListTrackIdsByGenreQueryValidator()
        => RuleFor(x => x.GenreId)
            .NotEmpty().WithMessage("Genre ID is required.");
}
