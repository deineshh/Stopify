using FluentValidation;

namespace SpotifyClone.Streaming.Application.Features.Radio.Queries.GetTrackRadio;

public sealed class GetTrackRadioQueryValidator
    : AbstractValidator<GetTrackRadioQuery>
{
    public GetTrackRadioQueryValidator()
        => RuleFor(x => x.TrackId)
            .NotEmpty().WithMessage("Track ID is required.");
}
