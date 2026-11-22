using FluentValidation;

namespace SpotifyClone.Ingestion.Application.Features.ImportBatches.Commands.PublishAnyway;

public sealed class PublishImportBatchCommandValidator
    : AbstractValidator<PublishImportBatchCommand>
{
    public PublishImportBatchCommandValidator()
        => RuleFor(x => x.BatchId)
            .NotEqual(Guid.Empty).WithMessage("Import ID is required.");
}
