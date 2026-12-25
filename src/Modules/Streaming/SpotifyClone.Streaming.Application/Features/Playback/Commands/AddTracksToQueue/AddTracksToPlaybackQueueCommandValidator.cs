using FluentValidation;

namespace SpotifyClone.Streaming.Application.Features.Playback.Commands.AddTracksToQueue;

public sealed class AddTracksToPlaybackQueueCommandValidator
    : AbstractValidator<AddTracksToPlaybackQueueCommand>
{
    private const int MaxTracks = 1000;

    public AddTracksToPlaybackQueueCommandValidator()
        => RuleFor(x => x.TrackIds)
            .NotEmpty().WithMessage("Track IDs are required.")
            .Must(ids => ids.Count <= MaxTracks).WithMessage($"No more than {MaxTracks} tracks can be added at once.")
            .ForEach(id => id.NotEmpty().WithMessage("Track ID is required."));
}
