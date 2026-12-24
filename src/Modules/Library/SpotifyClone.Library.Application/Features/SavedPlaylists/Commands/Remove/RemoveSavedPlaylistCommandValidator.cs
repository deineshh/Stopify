using FluentValidation;

namespace SpotifyClone.Library.Application.Features.SavedPlaylists.Commands.Remove;

public sealed class RemoveSavedPlaylistCommandValidator
    : AbstractValidator<RemoveSavedPlaylistCommand>
{
    public RemoveSavedPlaylistCommandValidator()
        => RuleFor(x => x.PlaylistId)
            .NotNull().WithMessage("Playlist ID is required.")
            .NotEqual(Guid.Empty).WithMessage("Playlist ID is required.");
}
