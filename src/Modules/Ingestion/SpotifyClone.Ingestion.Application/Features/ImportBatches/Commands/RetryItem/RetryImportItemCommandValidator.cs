using FluentValidation;

namespace SpotifyClone.Ingestion.Application.Features.ImportBatches.Commands.RetryItem;

public sealed class RetryImportItemCommandValidator
    : AbstractValidator<RetryImportItemCommand>
{
    public RetryImportItemCommandValidator()
        => RuleFor(x => x.BatchId)
            .NotEqual(Guid.Empty).WithMessage("Import ID is required.");
}
