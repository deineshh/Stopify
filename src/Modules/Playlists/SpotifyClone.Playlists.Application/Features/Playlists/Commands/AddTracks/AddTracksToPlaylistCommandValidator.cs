using FluentValidation;

namespace SpotifyClone.Playlists.Application.Features.Playlists.Commands.AddTracks;

public sealed class AddTracksToPlaylistCommandValidator
    : AbstractValidator<AddTracksToPlaylistCommand>
{
    private const int MaxTracks = 1000;

    public AddTracksToPlaylistCommandValidator()
    {
        RuleFor(x => x.PlaylistId)
            .NotEmpty().WithMessage("Playlist ID is required.");

        RuleFor(x => x.TrackIds)
            .NotEmpty().WithMessage("Track IDs are required.")
            .Must(ids => ids.Count <= MaxTracks).WithMessage($"No more than {MaxTracks} tracks can be added at once.")
            .ForEach(id => id.NotEmpty().WithMessage("Track ID is required."));
    }
}
