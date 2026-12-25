using FluentValidation;

namespace SpotifyClone.Streaming.Application.Features.Downloads.Queries.List;

public sealed class ListTrackDownloadsQueryValidator
    : AbstractValidator<ListTrackDownloadsQuery>
{
    public ListTrackDownloadsQueryValidator()
    {
        RuleFor(x => x.TrackIds)
            .NotNull().WithMessage("Track IDs are required.");

        RuleFor(x => x.Quality)
            .IsInEnum().WithMessage("Quality must be normal or high.");
    }
}
