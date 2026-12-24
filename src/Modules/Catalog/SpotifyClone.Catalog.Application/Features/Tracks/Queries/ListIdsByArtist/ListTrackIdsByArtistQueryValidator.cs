using FluentValidation;

namespace SpotifyClone.Catalog.Application.Features.Tracks.Queries.ListIdsByArtist;

public sealed class ListTrackIdsByArtistQueryValidator
    : AbstractValidator<ListTrackIdsByArtistQuery>
{
    public ListTrackIdsByArtistQueryValidator()
        => RuleFor(x => x.ArtistId)
            .NotEmpty().WithMessage("Artist ID is required.");
}
