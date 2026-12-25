using SpotifyClone.Shared.Kernel.IDs;

namespace SpotifyClone.Library.Domain.Aggregates.FollowedUsers;

public interface IFollowedUserRepository
{
    Task<FollowedUser?> GetAsync(
        UserId userId,
        UserId targetUserId,
        CancellationToken cancellationToken = default);

    /// <summary>Who the user follows, and who follows the user.</summary>
    Task<IEnumerable<FollowedUser>> GetAllByUserAsync(
        UserId userId,
        CancellationToken cancellationToken = default);

    Task AddAsync(
        FollowedUser followedUser,
        CancellationToken cancellationToken = default);

    Task DeleteAsync(
        FollowedUser followedUser,
        CancellationToken cancellationToken = default);

    Task DeleteAllAsync(
        IEnumerable<FollowedUser> followedUsers,
        CancellationToken cancellationToken = default);
}
