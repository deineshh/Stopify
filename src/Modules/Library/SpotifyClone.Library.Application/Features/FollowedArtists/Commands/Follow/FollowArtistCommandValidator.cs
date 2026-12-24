using FluentValidation;

namespace SpotifyClone.Library.Application.Features.FollowedArtists.Commands.Follow;

public sealed class FollowArtistCommandValidator
    : AbstractValidator<FollowArtistCommand>
{
    public FollowArtistCommandValidator()
        => RuleFor(x => x.ArtistId)
            .NotNull().WithMessage("Artist ID is required.")
            .NotEqual(Guid.Empty).WithMessage("Artist ID is required.");
}
