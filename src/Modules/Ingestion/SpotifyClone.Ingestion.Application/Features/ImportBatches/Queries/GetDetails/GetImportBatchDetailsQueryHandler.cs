using SpotifyClone.Ingestion.Application.Abstractions.Data;
using SpotifyClone.Ingestion.Application.Errors;
using SpotifyClone.Ingestion.Application.Services;
using SpotifyClone.Ingestion.Domain.Aggregates.ImportBatches.ValueObjects;
using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Primitives;
using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Queries;
using SpotifyClone.Shared.BuildingBlocks.Application.Results;

namespace SpotifyClone.Ingestion.Application.Features.ImportBatches.Queries.GetDetails;

internal sealed class GetImportBatchDetailsQueryHandler(
    IImportBatchReadService readService,
    ICurrentUser currentUser)
    : IQueryHandler<GetImportBatchDetailsQuery, ImportBatchDetails>
{
    private readonly IImportBatchReadService _readService = readService;
    private readonly ICurrentUser _currentUser = currentUser;

    public async Task<Result<ImportBatchDetails>> Handle(
        GetImportBatchDetailsQuery request,
        CancellationToken cancellationToken)
    {
        ImportBatchDetails? batch = await _readService.GetDetailsAsync(
            ImportBatchId.From(request.BatchId),
            cancellationToken);
        if (batch is null)
        {
            return Result.Failure<ImportBatchDetails>(ImportBatchErrors.NotFound);
        }

        if (!ImportBatchAccess.CanAccess(batch.RequestedBy, _currentUser))
        {
            return Result.Failure<ImportBatchDetails>(ImportBatchErrors.NotOwned);
        }

        return batch;
    }
}
