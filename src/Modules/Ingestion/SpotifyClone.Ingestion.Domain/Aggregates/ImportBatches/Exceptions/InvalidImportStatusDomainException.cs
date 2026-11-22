using SpotifyClone.Ingestion.Domain.Exceptions;

namespace SpotifyClone.Ingestion.Domain.Aggregates.ImportBatches.Exceptions;

public sealed class InvalidImportStatusDomainException(string message)
    : IngestionDomainExceptionBase(message);
