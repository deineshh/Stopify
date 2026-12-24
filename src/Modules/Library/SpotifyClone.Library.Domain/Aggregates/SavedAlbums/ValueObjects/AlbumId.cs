using SpotifyClone.Shared.BuildingBlocks.Domain.Primitives;

namespace SpotifyClone.Library.Domain.Aggregates.SavedAlbums.ValueObjects;

/// <summary>An album of the Catalog module.</summary>
public sealed record AlbumId : StronglyTypedId<Guid>
{
    private AlbumId(Guid value)
        : base(value)
    {
    }

    public static AlbumId From(Guid value)
        => new(value);
}
