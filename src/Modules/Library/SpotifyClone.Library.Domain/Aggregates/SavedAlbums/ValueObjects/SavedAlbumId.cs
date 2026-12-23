using SpotifyClone.Shared.BuildingBlocks.Domain.Primitives;

namespace SpotifyClone.Library.Domain.Aggregates.SavedAlbums.ValueObjects;

public sealed record SavedAlbumId : StronglyTypedId<Guid>
{
    private SavedAlbumId(Guid value)
        : base(value)
    {
    }

    public static SavedAlbumId New()
        => new(Guid.NewGuid());

    public static SavedAlbumId From(Guid value)
        => new(value);
}
