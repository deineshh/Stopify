using SpotifyClone.Ingestion.Application.Abstractions;

namespace SpotifyClone.Ingestion.Application.Features.ImportBatches.Commands.RetryItem;

/// <summary>Starts one failed song over.</summary>
public sealed record RetryImportItemCommand(
    Guid BatchId,
    Guid ItemId)
    : IIngestionPersistentCommand<RetryImportItemCommandResult>;
