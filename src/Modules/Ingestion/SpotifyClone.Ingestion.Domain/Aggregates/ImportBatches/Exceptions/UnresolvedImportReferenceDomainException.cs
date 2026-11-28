using SpotifyClone.Ingestion.Domain.Exceptions;

namespace SpotifyClone.Ingestion.Domain.Aggregates.ImportBatches.Exceptions;

public sealed class UnresolvedImportReferenceDomainException(string message)
    : IngestionDomainExceptionBase(message);
