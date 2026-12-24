using FluentValidation;

namespace SpotifyClone.Streaming.Application.Features.Playback.Queries.ListMostPlayed;

public sealed class ListMostPlayedTracksQueryValidator
    : AbstractValidator<ListMostPlayedTracksQuery>
{
    public ListMostPlayedTracksQueryValidator()
        => RuleFor(x => x.Limit)
            .GreaterThan(0).WithMessage("Limit must be greater than zero.");
}
