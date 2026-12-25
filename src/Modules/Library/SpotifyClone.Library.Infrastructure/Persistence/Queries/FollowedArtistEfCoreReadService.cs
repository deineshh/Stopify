using Microsoft.EntityFrameworkCore;
using SpotifyClone.Library.Application.Abstractions.Data;
using SpotifyClone.Library.Application.Features.FollowedArtists.Queries;
using SpotifyClone.Library.Infrastructure.Persistence.Database;
using SpotifyClone.Shared.BuildingBlocks.Application.Pagination;
using SpotifyClone.Shared.BuildingBlocks.Infrastructure.Persistence.Extensions;
using SpotifyClone.Shared.Kernel.IDs;

namespace SpotifyClone.Library.Infrastructure.Persistence.Queries;

internal sealed class FollowedArtistEfCoreReadService(
    LibraryAppDbContext context)
    : IFollowedArtistReadService
{
    private readonly LibraryAppDbContext _context = context;

    public async Task<PagedList<FollowedArtistSummary>> ListAsync(
        UserId userId,
        PaginationParams pagination,
        CancellationToken cancellationToken = default)
        => await _context.FollowedArtists
            .AsNoTracking()
            .Where(f => f.UserId == userId)
            .OrderByDescending(f => f.CreatedAtUtc)
            .Select(f => new FollowedArtistSummary(f.ArtistId.Value, f.CreatedAtUtc))
            .ToPagedListAsync(pagination, cancellationToken);

    public async Task<IReadOnlyList<Guid>> ListIdsAsync(
        UserId userId,
        CancellationToken cancellationToken = default)
        => await _context.FollowedArtists
            .AsNoTracking()
            .Where(f => f.UserId == userId)
            .Select(f => f.ArtistId.Value)
            .ToListAsync(cancellationToken);
}
