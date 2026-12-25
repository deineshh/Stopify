using FluentValidation;

namespace SpotifyClone.Streaming.Application.Features.Mixes.Queries.GetDetails;

public sealed class GetMixDetailsQueryValidator
    : AbstractValidator<GetMixDetailsQuery>
{
    public GetMixDetailsQueryValidator()
        => RuleFor(x => x.MixId)
            .NotEmpty().WithMessage("Mix ID is required.");
}
