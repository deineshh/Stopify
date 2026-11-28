using SpotifyClone.Ingestion.Application.Abstractions;
using SpotifyClone.Ingestion.Application.Errors;
using SpotifyClone.Ingestion.Application.Services;
using SpotifyClone.Ingestion.Domain.Aggregates.ImportBatches;
using SpotifyClone.Ingestion.Domain.Aggregates.ImportBatches.ValueObjects;
using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Commands;
using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Primitives;
using SpotifyClone.Shared.BuildingBlocks.Application.Results;

namespace SpotifyClone.Ingestion.Application.Features.ImportBatches.Commands.PublishAnyway;

internal sealed class PublishImportBatchCommandHandler(
    IIngestionUnitOfWork unit,
    ICurrentUser currentUser)
    : ICommandHandler<PublishImportBatchCommand, PublishImportBatchCommandResult>
{
    private readonly IIngestionUnitOfWork _unit = unit;
    private readonly ICurrentUser _currentUser = currentUser;

    public async Task<Result<PublishImportBatchCommandResult>> Handle(
        PublishImportBatchCommand request,
        CancellationToken cancellationToken)
    {
        ImportBatch? batch = await _unit.ImportBatches.GetByIdAsync(
            ImportBatchId.From(request.BatchId),
            cancellationToken);
        if (batch is null)
        {
            return Result.Failure<PublishImportBatchCommandResult>(ImportBatchErrors.NotFound);
        }

        if (!ImportBatchAccess.CanAccess(batch.RequestedBy.Value, _currentUser))
        {
            return Result.Failure<PublishImportBatchCommandResult>(ImportBatchErrors.NotOwned);
        }

        batch.RequestPublishAnyway();

        return new PublishImportBatchCommandResult();
    }
}
