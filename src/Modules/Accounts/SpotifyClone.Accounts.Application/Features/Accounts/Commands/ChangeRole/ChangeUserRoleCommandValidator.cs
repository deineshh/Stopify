using FluentValidation;
using SpotifyClone.Shared.BuildingBlocks.Application.Auth;

namespace SpotifyClone.Accounts.Application.Features.Accounts.Commands.ChangeRole;

public sealed class ChangeUserRoleCommandValidator
    : AbstractValidator<ChangeUserRoleCommand>
{
    public ChangeUserRoleCommandValidator()
    {
        RuleFor(x => x.UserId)
            .NotNull().WithMessage("User ID is required.")
            .NotEqual(Guid.Empty).WithMessage("User ID is required.");

        RuleFor(x => x.Role)
            .Must(role => UserRoles.AllRoles.Contains(role))
            .WithMessage($"Role must be one of: {string.Join(", ", UserRoles.AllRoles)}.");
    }
}
