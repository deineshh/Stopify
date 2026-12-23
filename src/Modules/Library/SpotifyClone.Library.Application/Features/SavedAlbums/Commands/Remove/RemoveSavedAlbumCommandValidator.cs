using FluentValidation;

namespace SpotifyClone.Library.Application.Features.SavedAlbums.Commands.Remove;

public sealed class RemoveSavedAlbumCommandValidator
    : AbstractValidator<RemoveSavedAlbumCommand>
{
    public RemoveSavedAlbumCommandValidator()
        => RuleFor(x => x.AlbumId)
            .NotNull().WithMessage("Album ID is required.")
            .NotEqual(Guid.Empty).WithMessage("Album ID is required.");
}
