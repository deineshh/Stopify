using Microsoft.EntityFrameworkCore;
using SpotifyClone.Catalog.Application.Abstractions.Data;
using SpotifyClone.Catalog.Application.Features.Lyrics.Queries;
using SpotifyClone.Catalog.Application.Models;
using SpotifyClone.Catalog.Domain.Aggregates.Lyrics;
using SpotifyClone.Catalog.Infrastructure.Persistence.Database;
using SpotifyClone.Shared.Kernel.IDs;

namespace SpotifyClone.Catalog.Infrastructure.Persistence.Queries;

internal sealed class TrackLyricsEfCoreReadService(
    CatalogAppDbContext context)
    : ITrackLyricsReadService
{
    private readonly CatalogAppDbContext _context = context;

    public async Task<TrackLyricsDetails?> GetDetailsAsync(
        TrackId trackId,
        CancellationToken cancellationToken = default)
    {
        TrackLyrics? lyrics = await _context.Lyrics
            .AsNoTracking()
            .SingleOrDefaultAsync(l => l.Id == trackId, cancellationToken);

        return lyrics is null
            ? null
            : new TrackLyricsDetails(
                lyrics.Id.Value,
                lyrics.IsSynced,
                lyrics.Lines.Select(l => new LyricsLineDetails(l.Text, l.StartMs)).ToList());
    }
}
