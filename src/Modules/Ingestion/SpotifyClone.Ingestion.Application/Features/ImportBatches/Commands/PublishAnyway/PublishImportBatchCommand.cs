using SpotifyClone.Ingestion.Application.Abstractions;

namespace SpotifyClone.Ingestion.Application.Features.ImportBatches.Commands.PublishAnyway;

/// <summary>Publishes the albums without the songs that failed.</summary>
public sealed record PublishImportBatchCommand(
    Guid BatchId)
    : IIngestionPersistentCommand<PublishImportBatchCommandResult>;
