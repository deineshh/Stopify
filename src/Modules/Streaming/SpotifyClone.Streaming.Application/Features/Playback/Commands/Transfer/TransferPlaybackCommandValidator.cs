using FluentValidation;

namespace SpotifyClone.Streaming.Application.Features.Playback.Commands.Transfer;

public sealed class TransferPlaybackCommandValidator
    : AbstractValidator<TransferPlaybackCommand>
{
    public TransferPlaybackCommandValidator()
    {
        RuleFor(x => x.DeviceId)
            .NotEmpty().WithMessage("Device ID is required.");

        RuleFor(x => x.TargetDeviceId)
            .NotEmpty().WithMessage("Target device ID is required.");
    }
}
