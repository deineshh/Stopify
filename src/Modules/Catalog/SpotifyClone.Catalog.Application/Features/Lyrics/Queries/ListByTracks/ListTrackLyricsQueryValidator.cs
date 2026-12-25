using FluentValidation;

namespace SpotifyClone.Catalog.Application.Features.Lyrics.Queries.ListByTracks;

public sealed class ListTrackLyricsQueryValidator
    : AbstractValidator<ListTrackLyricsQuery>
{
    public ListTrackLyricsQueryValidator()
        => RuleFor(x => x.TrackIds)
            .NotNull().WithMessage("Track IDs are required.");
}
