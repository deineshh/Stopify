using Microsoft.EntityFrameworkCore;
using SpotifyClone.Catalog.Application.Abstractions.Data;
using SpotifyClone.Catalog.Application.Features.Lyrics.Queries;
using SpotifyClone.Catalog.Application.Models;
using SpotifyClone.Catalog.Domain.Aggregates.Lyrics;
using SpotifyClone.Catalog.Domain.Aggregates.Tracks.Enums;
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

        return lyrics is null ? null : ToDetails(lyrics);
    }

    public async Task<IReadOnlyList<TrackLyricsDetails>> GetAllByTracksAsync(
        IReadOnlyCollection<TrackId> trackIds,
        CancellationToken cancellationToken = default)
    {
        List<TrackLyrics> lyrics = await _context.Lyrics
            .AsNoTracking()
            .Where(l => trackIds.Contains(l.Id))
            .ToListAsync(cancellationToken);

        return [.. lyrics.Select(ToDetails)];
    }

    public async Task<IReadOnlyList<Guid>> ListTracksToSearchAsync(
        int limit,
        CancellationToken cancellationToken = default)
    {
        DateTimeOffset now = DateTimeOffset.UtcNow;

        return await _context.Tracks
            .AsNoTracking()
            .Where(t => t.Status == TrackStatus.Published && t.ReleaseDate <= now)
            .Where(t => !_context.Lyrics.Any(l => l.Id == t.Id))
            .Where(t => !_context.LyricsSearches.Any(s =>
                s.Id == t.Id && (s.NextAttemptAt == null || s.NextAttemptAt > now)))
            .OrderByDescending(t => t.ReleaseDate)
            .ThenByDescending(t => t.CreatedAtUtc)
            .Select(t => t.Id.Value)
            .Take(limit)
            .ToListAsync(cancellationToken);
    }

    private static TrackLyricsDetails ToDetails(TrackLyrics lyrics)
        => new(
            lyrics.Id.Value,
            lyrics.IsSynced,
            lyrics.Provider,
            lyrics.Lines.Select(l => new LyricsLineDetails(l.Text, l.StartMs)).ToList());
}
