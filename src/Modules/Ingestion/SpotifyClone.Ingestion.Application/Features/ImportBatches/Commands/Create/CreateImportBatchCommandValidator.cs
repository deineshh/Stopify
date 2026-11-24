using FluentValidation;
using SpotifyClone.Ingestion.Domain.Aggregates.ImportBatches.Rules;
using SpotifyClone.Ingestion.Domain.Aggregates.ImportBatches.ValueObjects;

namespace SpotifyClone.Ingestion.Application.Features.ImportBatches.Commands.Create;

public sealed class CreateImportBatchCommandValidator
    : AbstractValidator<CreateImportBatchCommand>
{
    public CreateImportBatchCommandValidator()
    {
        RuleFor(x => x.Items)
            .NotEmpty().WithMessage("Add at least one song.")
            .Must(items => items.Count <= ImportBatchRules.MaxItems)
            .WithMessage($"An import can contain at most {ImportBatchRules.MaxItems} songs.");

        RuleForEach(x => x.Artists).ChildRules(artist =>
        {
            artist.RuleFor(a => a.Key).NotEmpty().MaximumLength(ResolutionKey.MaxLength);
            artist.RuleFor(a => a.Name)
                .NotEmpty().WithMessage("Every artist needs a name.")
                .MaximumLength(ImportBatchRules.ArtistNameMaxLength)
                .WithMessage($"Artist names can be at most {ImportBatchRules.ArtistNameMaxLength} characters long.");
        });

        RuleForEach(x => x.Albums).ChildRules(album =>
        {
            album.RuleFor(a => a.Key).NotEmpty().MaximumLength(ResolutionKey.MaxLength);
            album.RuleFor(a => a.Title)
                .NotEmpty().WithMessage("Every album needs a title.")
                .MaximumLength(ImportBatchRules.AlbumTitleMaxLength)
                .WithMessage($"Album titles can be at most {ImportBatchRules.AlbumTitleMaxLength} characters long.");
            album.RuleFor(a => a.CoverSourceUrl)
                .Must(BeHttpUrl).When(a => a.CoverSourceUrl is not null)
                .WithMessage("The cover link is not valid.");
        });

        RuleForEach(x => x.Items).ChildRules(item =>
        {
            item.RuleFor(i => i.ExternalId).NotEmpty().MaximumLength(ImportSource.MaxExternalIdLength);
            item.RuleFor(i => i.Title)
                .NotEmpty().WithMessage("Every song needs a title.")
                .MaximumLength(ImportBatchRules.TrackTitleMaxLength)
                .WithMessage($"Song titles can be at most {ImportBatchRules.TrackTitleMaxLength} characters long.");
            item.RuleFor(i => i.MainArtistKeys).NotEmpty().WithMessage("Every song needs a main artist.");
            item.RuleFor(i => i.AlbumKey).NotEmpty().WithMessage("Every song needs an album.");

            // Catalog's Track.Create rejects a track without a genre or a mood.
            item.RuleFor(i => i.GenreIds).NotEmpty().WithMessage("Every song needs at least one genre.");
            item.RuleFor(i => i.MoodIds).NotEmpty().WithMessage("Every song needs at least one mood.");
        });
    }

    private static bool BeHttpUrl(string? url)
        => Uri.TryCreate(url, UriKind.Absolute, out Uri? uri) &&
            (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp);
}
