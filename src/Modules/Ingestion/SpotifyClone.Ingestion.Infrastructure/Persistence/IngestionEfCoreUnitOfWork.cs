using MediatR;
using SpotifyClone.Ingestion.Application.Abstractions;
using SpotifyClone.Ingestion.Domain.Aggregates.ImportBatches;
using SpotifyClone.Ingestion.Infrastructure.Persistence.Database;
using SpotifyClone.Shared.BuildingBlocks.Infrastructure.Persistence;

namespace SpotifyClone.Ingestion.Infrastructure.Persistence;

internal sealed class IngestionEfCoreUnitOfWork(
    IngestionAppDbContext context,
    IImportBatchRepository importBatches,
    IPublisher publisher)
    : EfCoreUnitOfWorkBase<IngestionAppDbContext>(context, publisher),
    IIngestionUnitOfWork
{
    public IImportBatchRepository ImportBatches => importBatches;
}
