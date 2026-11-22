using FluentValidation;

namespace SpotifyClone.Ingestion.Application.Features.ImportBatches.Queries.SearchAlbums;

public sealed class SearchImportAlbumsQueryValidator
    : AbstractValidator<SearchImportAlbumsQuery>
{
    public SearchImportAlbumsQueryValidator()
        => RuleFor(x => x.Query)
            .NotEmpty().WithMessage("Type an album title to search.")
            .MaximumLength(100).WithMessage("The search is too long.");
}
