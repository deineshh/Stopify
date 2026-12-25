using FluentValidation;

namespace SpotifyClone.Streaming.Application.Features.Playback.Queries.ListTop;

public sealed class ListTopTracksQueryValidator
    : AbstractValidator<ListTopTracksQuery>
{
    public ListTopTracksQueryValidator()
        => RuleFor(x => x.Limit)
            .GreaterThan(0).WithMessage("Limit must be greater than zero.");
}
