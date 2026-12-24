using FluentValidation;

namespace SpotifyClone.Streaming.Application.Features.Playback.Commands.SkipToNext;

public sealed class SkipToNextTrackCommandValidator
    : AbstractValidator<SkipToNextTrackCommand>
{
    public SkipToNextTrackCommandValidator()
    {
        RuleFor(x => x.DeviceId)
            .NotNull().WithMessage("Device ID is required.")
            .NotEqual(Guid.Empty).WithMessage("Device ID is required.");

        RuleFor(x => x.TrackId)
            .NotEqual(Guid.Empty).WithMessage("Track ID can't be empty.");
    }
}
