using FluentValidation;

namespace SpotifyClone.Ingestion.Application.Features.ImportBatches.Queries.GetDetails;

public sealed class GetImportBatchDetailsQueryValidator
    : AbstractValidator<GetImportBatchDetailsQuery>
{
    public GetImportBatchDetailsQueryValidator()
        => RuleFor(x => x.BatchId)
            .NotEqual(Guid.Empty).WithMessage("Import ID is required.");
}
