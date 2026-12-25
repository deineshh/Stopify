using SpotifyClone.Library.Domain.Aggregates.FollowedUsers.ValueObjects;
using SpotifyClone.Shared.BuildingBlocks.Domain.Primitives;
using SpotifyClone.Shared.Kernel.IDs;

namespace SpotifyClone.Library.Domain.Aggregates.FollowedUsers;

/// <summary>Another user a user follows, since <c>CreatedAtUtc</c>.</summary>
public sealed class FollowedUser : AggregateRoot<FollowedUserId, Guid>
{
    /// <summary>Who follows.</summary>
    public UserId UserId { get; private set; } = null!;

    /// <summary>Who is followed.</summary>
    public UserId TargetUserId { get; private set; } = null!;

    public static FollowedUser Create(
        FollowedUserId id,
        UserId userId,
        UserId targetUserId)
    {
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(userId);
        ArgumentNullException.ThrowIfNull(targetUserId);

        return new FollowedUser(id, userId, targetUserId);
    }

    private FollowedUser(
        FollowedUserId id,
        UserId userId,
        UserId targetUserId)
        : base(id)
    {
        UserId = userId;
        TargetUserId = targetUserId;
    }

    private FollowedUser()
    {
    }
}
