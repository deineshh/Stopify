using FluentValidation;

namespace SpotifyClone.Ingestion.Application.Features.ImportBatches.Queries.SearchArtists;

public sealed class SearchImportArtistsQueryValidator
    : AbstractValidator<SearchImportArtistsQuery>
{
    public SearchImportArtistsQueryValidator()
        => RuleFor(x => x.Query)
            .NotEmpty().WithMessage("Type an artist name to search.")
            .MaximumLength(100).WithMessage("The search is too long.");
}
