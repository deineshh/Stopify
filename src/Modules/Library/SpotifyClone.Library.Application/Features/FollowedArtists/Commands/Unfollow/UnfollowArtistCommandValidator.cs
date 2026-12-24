using FluentValidation;

namespace SpotifyClone.Library.Application.Features.FollowedArtists.Commands.Unfollow;

public sealed class UnfollowArtistCommandValidator
    : AbstractValidator<UnfollowArtistCommand>
{
    public UnfollowArtistCommandValidator()
        => RuleFor(x => x.ArtistId)
            .NotNull().WithMessage("Artist ID is required.")
            .NotEqual(Guid.Empty).WithMessage("Artist ID is required.");
}
