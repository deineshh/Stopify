using SpotifyClone.Shared.BuildingBlocks.Domain.Primitives;

namespace SpotifyClone.Library.Domain.Aggregates.FollowedArtists.ValueObjects;

public sealed record FollowedArtistId : StronglyTypedId<Guid>
{
    private FollowedArtistId(Guid value)
        : base(value)
    {
    }

    public static FollowedArtistId New()
        => new(Guid.NewGuid());

    public static FollowedArtistId From(Guid value)
        => new(value);
}
