using Microsoft.EntityFrameworkCore;
using SpotifyClone.Library.Domain.Aggregates.FollowedUsers;
using SpotifyClone.Library.Infrastructure.Persistence.Database;
using SpotifyClone.Shared.Kernel.IDs;

namespace SpotifyClone.Library.Infrastructure.Persistence.Repositories;

internal sealed class FollowedUserEfCoreRepository(LibraryAppDbContext context)
    : IFollowedUserRepository
{
    private readonly DbSet<FollowedUser> _followedUsers = context.FollowedUsers;

    public async Task<FollowedUser?> GetAsync(
        UserId userId,
        UserId targetUserId,
        CancellationToken cancellationToken = default)
        => await _followedUsers
            .Where(f => f.UserId == userId && f.TargetUserId == targetUserId)
            .SingleOrDefaultAsync(cancellationToken);

    public async Task<IEnumerable<FollowedUser>> GetAllByUserAsync(
        UserId userId,
        CancellationToken cancellationToken = default)
        => await _followedUsers
            .Where(f => f.UserId == userId || f.TargetUserId == userId)
            .ToListAsync(cancellationToken);

    public async Task AddAsync(
        FollowedUser followedUser,
        CancellationToken cancellationToken = default)
        => await _followedUsers.AddAsync(followedUser, cancellationToken);

    public async Task DeleteAsync(
        FollowedUser followedUser,
        CancellationToken cancellationToken = default)
        => _followedUsers.Remove(followedUser);

    public async Task DeleteAllAsync(
        IEnumerable<FollowedUser> followedUsers,
        CancellationToken cancellationToken = default)
        => _followedUsers.RemoveRange(followedUsers);
}
