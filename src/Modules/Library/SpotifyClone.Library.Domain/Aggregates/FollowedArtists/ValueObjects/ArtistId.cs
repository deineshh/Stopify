using SpotifyClone.Shared.BuildingBlocks.Domain.Primitives;

namespace SpotifyClone.Library.Domain.Aggregates.FollowedArtists.ValueObjects;

/// <summary>An artist of the Catalog module.</summary>
public sealed record ArtistId : StronglyTypedId<Guid>
{
    private ArtistId(Guid value)
        : base(value)
    {
    }

    public static ArtistId From(Guid value)
        => new(value);
}
