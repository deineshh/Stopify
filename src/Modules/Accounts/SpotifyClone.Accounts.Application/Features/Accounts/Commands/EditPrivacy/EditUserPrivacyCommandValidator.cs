using FluentValidation;

namespace SpotifyClone.Accounts.Application.Features.Accounts.Commands.EditPrivacy;

public sealed class EditUserPrivacyCommandValidator
    : AbstractValidator<EditUserPrivacyCommand>
{
    public EditUserPrivacyCommandValidator()
        => RuleFor(x => x.UserId)
            .NotNull().WithMessage("User ID is required.")
            .NotEqual(Guid.Empty).WithMessage("User ID is required.");
}
