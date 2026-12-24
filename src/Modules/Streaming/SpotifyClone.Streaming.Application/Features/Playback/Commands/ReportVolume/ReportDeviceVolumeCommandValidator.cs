using FluentValidation;

namespace SpotifyClone.Streaming.Application.Features.Playback.Commands.ReportVolume;

public sealed class ReportDeviceVolumeCommandValidator
    : AbstractValidator<ReportDeviceVolumeCommand>
{
    public ReportDeviceVolumeCommandValidator()
    {
        RuleFor(x => x.DeviceId)
            .NotEmpty().WithMessage("Device ID is required.");

        RuleFor(x => x.Volume)
            .InclusiveBetween(0, 100).WithMessage("Volume must be between 0 and 100.");
    }
}
