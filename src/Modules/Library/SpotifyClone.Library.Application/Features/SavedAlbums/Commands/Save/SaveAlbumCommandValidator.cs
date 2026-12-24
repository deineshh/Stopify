using FluentValidation;

namespace SpotifyClone.Library.Application.Features.SavedAlbums.Commands.Save;

public sealed class SaveAlbumCommandValidator
    : AbstractValidator<SaveAlbumCommand>
{
    public SaveAlbumCommandValidator()
        => RuleFor(x => x.AlbumId)
            .NotNull().WithMessage("Album ID is required.")
            .NotEqual(Guid.Empty).WithMessage("Album ID is required.");
}
