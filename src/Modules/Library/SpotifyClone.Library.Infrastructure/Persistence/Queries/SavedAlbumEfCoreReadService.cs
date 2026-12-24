using Microsoft.EntityFrameworkCore;
using SpotifyClone.Library.Application.Abstractions.Data;
using SpotifyClone.Library.Application.Features.SavedAlbums.Queries;
using SpotifyClone.Library.Infrastructure.Persistence.Database;
using SpotifyClone.Shared.BuildingBlocks.Application.Pagination;
using SpotifyClone.Shared.BuildingBlocks.Infrastructure.Persistence.Extensions;
using SpotifyClone.Shared.Kernel.IDs;

namespace SpotifyClone.Library.Infrastructure.Persistence.Queries;

internal sealed class SavedAlbumEfCoreReadService(
    LibraryAppDbContext context)
    : ISavedAlbumReadService
{
    private readonly LibraryAppDbContext _context = context;

    public async Task<PagedList<SavedAlbumSummary>> ListAsync(
        UserId userId,
        PaginationParams pagination,
        CancellationToken cancellationToken = default)
        => await _context.SavedAlbums
            .AsNoTracking()
            .Where(s => s.UserId == userId)
            .OrderByDescending(s => s.CreatedAtUtc)
            .Select(s => new SavedAlbumSummary(s.AlbumId.Value, s.CreatedAtUtc))
            .ToPagedListAsync(pagination, cancellationToken);
}
