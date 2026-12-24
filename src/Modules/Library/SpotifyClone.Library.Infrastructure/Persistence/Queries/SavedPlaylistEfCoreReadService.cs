using Microsoft.EntityFrameworkCore;
using SpotifyClone.Library.Application.Abstractions.Data;
using SpotifyClone.Library.Application.Features.SavedPlaylists.Queries;
using SpotifyClone.Library.Infrastructure.Persistence.Database;
using SpotifyClone.Shared.BuildingBlocks.Application.Pagination;
using SpotifyClone.Shared.BuildingBlocks.Infrastructure.Persistence.Extensions;
using SpotifyClone.Shared.Kernel.IDs;

namespace SpotifyClone.Library.Infrastructure.Persistence.Queries;

internal sealed class SavedPlaylistEfCoreReadService(
    LibraryAppDbContext context)
    : ISavedPlaylistReadService
{
    private readonly LibraryAppDbContext _context = context;

    public async Task<PagedList<SavedPlaylistSummary>> ListAsync(
        UserId userId,
        PaginationParams pagination,
        CancellationToken cancellationToken = default)
        => await _context.SavedPlaylists
            .AsNoTracking()
            .Where(s => s.UserId == userId)
            .OrderByDescending(s => s.CreatedAtUtc)
            .Select(s => new SavedPlaylistSummary(s.PlaylistId.Value, s.CreatedAtUtc))
            .ToPagedListAsync(pagination, cancellationToken);
}
