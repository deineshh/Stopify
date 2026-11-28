using SpotifyClone.Shared.BuildingBlocks.Domain.Primitives;

namespace SpotifyClone.Ingestion.Domain.Aggregates.ImportBatches.ValueObjects;

public sealed record ImportBatchId : StronglyTypedId<Guid>
{
    private ImportBatchId(Guid value)
        : base(value)
    {
    }

    public static ImportBatchId New()
        => new(Guid.NewGuid());

    public static ImportBatchId From(Guid value)
        => new(value);
}
