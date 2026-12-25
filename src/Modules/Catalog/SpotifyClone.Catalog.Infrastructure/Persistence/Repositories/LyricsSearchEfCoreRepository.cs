using Microsoft.EntityFrameworkCore;
using SpotifyClone.Catalog.Domain.Aggregates.Lyrics;
using SpotifyClone.Catalog.Infrastructure.Persistence.Database;
using SpotifyClone.Shared.Kernel.IDs;

namespace SpotifyClone.Catalog.Infrastructure.Persistence.Repositories;

internal sealed class LyricsSearchEfCoreRepository(CatalogAppDbContext context)
    : ILyricsSearchRepository
{
    private readonly DbSet<LyricsSearch> _searches = context.LyricsSearches;

    public async Task<LyricsSearch?> GetByTrackIdAsync(
        TrackId trackId,
        CancellationToken cancellationToken = default)
        => await _searches.SingleOrDefaultAsync(s => s.Id == trackId, cancellationToken);

    public async Task AddAsync(
        LyricsSearch search,
        CancellationToken cancellationToken = default)
        => await _searches.AddAsync(search, cancellationToken);
}
