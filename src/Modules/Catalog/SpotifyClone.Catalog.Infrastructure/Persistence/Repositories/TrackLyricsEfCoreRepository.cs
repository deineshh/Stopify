using Microsoft.EntityFrameworkCore;
using SpotifyClone.Catalog.Domain.Aggregates.Lyrics;
using SpotifyClone.Catalog.Infrastructure.Persistence.Database;
using SpotifyClone.Shared.Kernel.IDs;

namespace SpotifyClone.Catalog.Infrastructure.Persistence.Repositories;

internal sealed class TrackLyricsEfCoreRepository(CatalogAppDbContext context)
    : ITrackLyricsRepository
{
    private readonly DbSet<TrackLyrics> _lyrics = context.Lyrics;

    public async Task<TrackLyrics?> GetByTrackIdAsync(
        TrackId trackId,
        CancellationToken cancellationToken = default)
        => await _lyrics.SingleOrDefaultAsync(l => l.Id == trackId, cancellationToken);

    public async Task AddAsync(
        TrackLyrics lyrics,
        CancellationToken cancellationToken = default)
        => await _lyrics.AddAsync(lyrics, cancellationToken);

    public async Task DeleteAsync(
        TrackLyrics lyrics,
        CancellationToken cancellationToken = default)
        => _lyrics.Remove(lyrics);
}
