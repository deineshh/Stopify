using SpotifyClone.Ingestion.Domain.Aggregates.ImportBatches;
using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions;

namespace SpotifyClone.Ingestion.Application.Abstractions;

public interface IIngestionUnitOfWork : IUnitOfWork
{
    IImportBatchRepository ImportBatches { get; }
}
