using FluentValidation;
using SpotifyClone.Streaming.Domain.ValueObjects;

namespace SpotifyClone.Streaming.Application.Features.Playback.Commands.RecordOfflinePlays;

public sealed class RecordOfflinePlaysCommandValidator
    : AbstractValidator<RecordOfflinePlaysCommand>
{
    private const int MaxPlays = 500;

    public RecordOfflinePlaysCommandValidator()
    {
        RuleFor(x => x.Plays)
            .NotEmpty().WithMessage("Plays are required.")
            .Must(plays => plays.Count <= MaxPlays).WithMessage($"No more than {MaxPlays} plays can be recorded at once.");

        RuleForEach(x => x.Plays).ChildRules(play =>
        {
            play.RuleFor(p => p.Id)
                .NotEmpty().WithMessage("Play ID is required.");

            play.RuleFor(p => p.TrackId)
                .NotEmpty().WithMessage("Track ID is required.");

            play.RuleFor(p => p.ContextType)
                .NotEmpty().WithMessage("Context type is required.")
                .Must((p, type) => PlaybackContext.IsValid(type, p.ContextExternalId)).WithMessage("Context is invalid.")
                .When(p => !string.IsNullOrEmpty(p.ContextType), ApplyConditionTo.CurrentValidator);
        });
    }
}
