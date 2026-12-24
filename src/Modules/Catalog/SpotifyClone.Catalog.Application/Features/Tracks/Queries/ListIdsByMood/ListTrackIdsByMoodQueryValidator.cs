using FluentValidation;

namespace SpotifyClone.Catalog.Application.Features.Tracks.Queries.ListIdsByMood;

public sealed class ListTrackIdsByMoodQueryValidator
    : AbstractValidator<ListTrackIdsByMoodQuery>
{
    public ListTrackIdsByMoodQueryValidator()
        => RuleFor(x => x.MoodId)
            .NotEmpty().WithMessage("Mood ID is required.");
}
