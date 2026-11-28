using SpotifyClone.Shared.BuildingBlocks.Domain.Primitives;

namespace SpotifyClone.Ingestion.Domain.Aggregates.ImportBatches.ValueObjects;

public sealed record ImportItemId : StronglyTypedId<Guid>
{
    private ImportItemId(Guid value)
        : base(value)
    {
    }

    public static ImportItemId New()
        => new(Guid.NewGuid());

    public static ImportItemId From(Guid value)
        => new(value);
}
