using SpotifyClone.Ingestion.Domain.Exceptions;

namespace SpotifyClone.Ingestion.Domain.Aggregates.ImportBatches.Exceptions;

public sealed class ImportBatchLimitExceededDomainException(string message)
    : IngestionDomainExceptionBase(message);
