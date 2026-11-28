using FluentValidation;

namespace SpotifyClone.Ingestion.Application.Features.ImportBatches.Queries.ResolveReferences;

public sealed class ResolveImportReferencesQueryValidator
    : AbstractValidator<ResolveImportReferencesQuery>
{
    public const int MaxNames = 200;

    public ResolveImportReferencesQueryValidator()
        => RuleFor(x => x.ArtistNames.Count + x.AlbumTitles.Count)
            .LessThanOrEqualTo(MaxNames).WithMessage($"Resolve at most {MaxNames} names at once.")
            .OverridePropertyName("Names");
}
