using FluentValidation;

namespace SpotifyClone.Library.Application.Features.SavedPlaylists.Commands.Save;

public sealed class SavePlaylistCommandValidator
    : AbstractValidator<SavePlaylistCommand>
{
    public SavePlaylistCommandValidator()
        => RuleFor(x => x.PlaylistId)
            .NotNull().WithMessage("Playlist ID is required.")
            .NotEqual(Guid.Empty).WithMessage("Playlist ID is required.");
}
