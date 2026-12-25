using FluentValidation;

namespace SpotifyClone.Library.Application.Features.FollowedUsers.Commands.Follow;

public sealed class FollowUserCommandValidator
    : AbstractValidator<FollowUserCommand>
{
    public FollowUserCommandValidator()
        => RuleFor(x => x.UserId)
            .NotNull().WithMessage("User ID is required.")
            .NotEqual(Guid.Empty).WithMessage("User ID is required.");
}
