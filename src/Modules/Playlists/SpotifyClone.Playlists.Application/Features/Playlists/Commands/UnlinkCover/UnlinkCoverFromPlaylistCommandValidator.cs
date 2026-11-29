using FluentValidation;

namespace SpotifyClone.Playlists.Application.Features.Playlists.Commands.UnlinkCover;

public sealed class UnlinkCoverFromPlaylistCommandValidator
    : AbstractValidator<UnlinkCoverFromPlaylistCommand>
{
    public UnlinkCoverFromPlaylistCommandValidator()
        => RuleFor(x => x.PlaylistId)
            .NotNull().WithMessage("Playlist ID is required.")
            .NotEqual(Guid.Empty).WithMessage("Playlist ID is required.");
}
