using Microsoft.EntityFrameworkCore;
using SpotifyClone.Library.Application.Abstractions.Data;
using SpotifyClone.Library.Application.Features.FollowedUsers.Queries;
using SpotifyClone.Library.Infrastructure.Persistence.Database;
using SpotifyClone.Shared.BuildingBlocks.Application.Pagination;
using SpotifyClone.Shared.BuildingBlocks.Infrastructure.Persistence.Extensions;
using SpotifyClone.Shared.Kernel.IDs;

namespace SpotifyClone.Library.Infrastructure.Persistence.Queries;

internal sealed class FollowedUserEfCoreReadService(
    LibraryAppDbContext context)
    : IFollowedUserReadService
{
    private readonly LibraryAppDbContext _context = context;

    public async Task<PagedList<FollowedUserSummary>> ListFollowedAsync(
        UserId userId,
        PaginationParams pagination,
        CancellationToken cancellationToken = default)
        => await _context.FollowedUsers
            .AsNoTracking()
            .Where(f => f.UserId == userId)
            .OrderByDescending(f => f.CreatedAtUtc)
            .Select(f => new FollowedUserSummary(f.TargetUserId.Value, f.CreatedAtUtc))
            .ToPagedListAsync(pagination, cancellationToken);

    public async Task<IReadOnlyList<Guid>> ListFollowedIdsAsync(
        UserId userId,
        CancellationToken cancellationToken = default)
        => await _context.FollowedUsers
            .AsNoTracking()
            .Where(f => f.UserId == userId)
            .Select(f => f.TargetUserId.Value)
            .ToListAsync(cancellationToken);

    public async Task<PagedList<FollowedUserSummary>> ListFollowersAsync(
        UserId userId,
        PaginationParams pagination,
        CancellationToken cancellationToken = default)
        => await _context.FollowedUsers
            .AsNoTracking()
            .Where(f => f.TargetUserId == userId)
            .OrderByDescending(f => f.CreatedAtUtc)
            .Select(f => new FollowedUserSummary(f.UserId.Value, f.CreatedAtUtc))
            .ToPagedListAsync(pagination, cancellationToken);
}
