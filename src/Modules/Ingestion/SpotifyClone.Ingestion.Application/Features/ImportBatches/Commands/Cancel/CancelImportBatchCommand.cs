using SpotifyClone.Ingestion.Application.Abstractions;

namespace SpotifyClone.Ingestion.Application.Features.ImportBatches.Commands.Cancel;

/// <summary>Stops an import before it has created anything in the catalog.</summary>
public sealed record CancelImportBatchCommand(
    Guid BatchId)
    : IIngestionPersistentCommand<CancelImportBatchCommandResult>;
