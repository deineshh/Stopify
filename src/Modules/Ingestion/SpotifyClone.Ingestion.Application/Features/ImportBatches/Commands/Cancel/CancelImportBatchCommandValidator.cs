using FluentValidation;

namespace SpotifyClone.Ingestion.Application.Features.ImportBatches.Commands.Cancel;

public sealed class CancelImportBatchCommandValidator
    : AbstractValidator<CancelImportBatchCommand>
{
    public CancelImportBatchCommandValidator()
        => RuleFor(x => x.BatchId)
            .NotEqual(Guid.Empty).WithMessage("Import ID is required.");
}
