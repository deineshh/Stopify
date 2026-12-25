using SpotifyClone.Shared.BuildingBlocks.Domain.Primitives;

namespace SpotifyClone.Library.Domain.Aggregates.FollowedUsers.ValueObjects;

public sealed record FollowedUserId : StronglyTypedId<Guid>
{
    private FollowedUserId(Guid value)
        : base(value)
    {
    }

    public static FollowedUserId New()
        => new(Guid.NewGuid());

    public static FollowedUserId From(Guid value)
        => new(value);
}
