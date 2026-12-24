using FluentValidation;
using SpotifyClone.Streaming.Application.Abstractions.Services.Models;
using SpotifyClone.Streaming.Domain.ValueObjects;

namespace SpotifyClone.Streaming.Application.Features.Playback.Commands.Control;

public sealed class ControlPlaybackCommandValidator
    : AbstractValidator<ControlPlaybackCommand>
{
    public ControlPlaybackCommandValidator()
    {
        RuleFor(x => x.DeviceId)
            .NotEmpty().WithMessage("Device ID is required.");

        RuleFor(x => x.Control.Action)
            .Must(a => PlaybackControlActions.All.Contains(a)).WithMessage("Unknown action.");

        When(x => x.Control.Action == PlaybackControlActions.Seek, () =>
            RuleFor(x => x.Control.Value)
                .NotNull().WithMessage("Position is required.")
                .GreaterThanOrEqualTo(0).WithMessage("Position must be greater than or equal to zero."));

        When(x => x.Control.Action == PlaybackControlActions.Volume, () =>
            RuleFor(x => x.Control.Value)
                .NotNull().WithMessage("Volume is required.")
                .InclusiveBetween(0, 100).WithMessage("Volume must be between 0 and 100."));

        When(x => x.Control.Action == PlaybackControlActions.Play, () =>
            RuleFor(x => x.Control.Target)
                .Must(t => t is not null && PlaybackContext.IsValid(t.ContextType, t.ContextExternalId))
                .WithMessage("Something to play is required."));
    }
}
