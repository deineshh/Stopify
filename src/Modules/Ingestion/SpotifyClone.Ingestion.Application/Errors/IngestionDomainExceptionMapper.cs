using SpotifyClone.Ingestion.Application.Errors;
using SpotifyClone.Ingestion.Domain.Aggregates.ImportBatches.Exceptions;
using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Mappers;
using SpotifyClone.Shared.BuildingBlocks.Application.Errors;
using SpotifyClone.Shared.BuildingBlocks.Domain.Primitives;

namespace SpotifyClone.Ingestion.Application.Errors;

public sealed class IngestionDomainExceptionMapper : IDomainExceptionMapper
{
    public Error MapToError(DomainExceptionBase domainException)
        => domainException switch
        {
            InvalidImportBatchDomainException e => new Error(ImportBatchErrors.InvalidBatch.Code, e.Message),
            UnresolvedImportReferenceDomainException => ImportBatchErrors.UnresolvedReference,
            ImportBatchLimitExceededDomainException => ImportBatchErrors.LimitExceeded,
            InvalidImportStatusDomainException e => new Error(ImportBatchErrors.InvalidStatus.Code, e.Message),
            InvalidImportSourceDomainException => ImportBatchErrors.InvalidSource,

            // Other
            _ => CommonErrors.Unknown
        };
}
