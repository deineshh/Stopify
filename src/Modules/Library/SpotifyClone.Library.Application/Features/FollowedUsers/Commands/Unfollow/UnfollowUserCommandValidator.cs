using FluentValidation;

namespace SpotifyClone.Library.Application.Features.FollowedUsers.Commands.Unfollow;

public sealed class UnfollowUserCommandValidator
    : AbstractValidator<UnfollowUserCommand>
{
    public UnfollowUserCommandValidator()
        => RuleFor(x => x.UserId)
            .NotNull().WithMessage("User ID is required.")
            .NotEqual(Guid.Empty).WithMessage("User ID is required.");
}
