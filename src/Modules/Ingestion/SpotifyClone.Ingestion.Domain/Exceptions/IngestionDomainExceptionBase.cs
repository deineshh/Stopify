using SpotifyClone.Shared.BuildingBlocks.Domain.Primitives;

namespace SpotifyClone.Ingestion.Domain.Exceptions;

public abstract class IngestionDomainExceptionBase : DomainExceptionBase
{
    protected IngestionDomainExceptionBase(string message)
        : base(message)
    {
    }
}
