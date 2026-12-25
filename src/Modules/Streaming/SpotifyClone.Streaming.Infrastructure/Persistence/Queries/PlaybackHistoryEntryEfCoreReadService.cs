using Microsoft.EntityFrameworkCore;
using SpotifyClone.Shared.BuildingBlocks.Application.Pagination;
using SpotifyClone.Shared.BuildingBlocks.Infrastructure.Persistence.Extensions;
using SpotifyClone.Shared.Kernel.IDs;
using SpotifyClone.Streaming.Application.Abstractions.Data;
using SpotifyClone.Streaming.Application.Features.Playback.Queries;
using SpotifyClone.Streaming.Domain.Aggregates.PlaybackHistoryEntries;
using SpotifyClone.Streaming.Domain.Aggregates.PlaybackHistoryEntries.ValueObjects;
using SpotifyClone.Streaming.Domain.ValueObjects;
using SpotifyClone.Streaming.Infrastructure.Persistence.Database;

namespace SpotifyClone.Streaming.Infrastructure.Persistence.Queries;

internal sealed class PlaybackHistoryEntryEfCoreReadService(
    StreamingAppDbContext context)
    : IPlaybackHistoryEntryReadService
{
    private static readonly string[] _recentContextTypes =
        [ PlaybackContext.AlbumType, PlaybackContext.PlaylistType, PlaybackContext.ArtistType ];

    public readonly StreamingAppDbContext _context = context;

    public async Task<PlaybackHistoryEntryDetails?> GetDetailsAsync(
        PlaybackHistoryEntryId id,
        CancellationToken cancellationToken = default)
        => await _context.PlaybackHistoryEntries
        .AsNoTracking()
        .Where(e => e.Id == id)
        .Select(e => new PlaybackHistoryEntryDetails(
            e.Id.Value,
            e.UserId.Value,
            e.TrackId.Value,
            e.Context.Type,
            e.Context.ExternalId == null ? null : e.Context.ExternalId.Value,
            e.PlayedAtUtc))
        .SingleOrDefaultAsync(cancellationToken);

    public async Task<IReadOnlySet<PlaybackHistoryEntryId>> ListExistingIdsAsync(
        IReadOnlyCollection<PlaybackHistoryEntryId> ids,
        CancellationToken cancellationToken = default)
        => await _context.PlaybackHistoryEntries
        .AsNoTracking()
        .Where(e => ids.Contains(e.Id))
        .Select(e => e.Id)
        .ToHashSetAsync(cancellationToken);

    public async Task<PagedList<RecentlyPlayedContextSummary>> ListRecentContextsAsync(
        UserId userId,
        PaginationParams pagination,
        CancellationToken cancellationToken = default)
        => await _context.PlaybackHistoryEntries
        .AsNoTracking()
        .Where(e => e.UserId == userId && e.Context.ExternalId != null && _recentContextTypes.Contains(e.Context.Type))
        .GroupBy(e => new { e.Context.Type, e.Context.ExternalId })
        .OrderByDescending(g => g.Max(e => e.PlayedAtUtc))
        .Select(g => new RecentlyPlayedContextSummary(
            g.Key.Type,
            g.Key.ExternalId!.Value,
            g.Max(e => e.PlayedAtUtc)))
        .ToPagedListAsync(pagination, cancellationToken);

    public async Task<IReadOnlyList<TrackPlaysSummary>> ListMostPlayedTracksAsync(
        IReadOnlyCollection<TrackId>? trackIds,
        DateTimeOffset recentSinceUtc,
        int limit,
        CancellationToken cancellationToken = default)
        => await ListMostPlayedTracksAsync(
            _context.PlaybackHistoryEntries.Where(e => trackIds == null || trackIds.Contains(e.TrackId)),
            recentSinceUtc,
            limit,
            cancellationToken);

    public async Task<IReadOnlyList<TrackPlaysSummary>> ListMostPlayedTracksByUserAsync(
        UserId userId,
        DateTimeOffset recentSinceUtc,
        int limit,
        CancellationToken cancellationToken = default)
        => await ListMostPlayedTracksAsync(
            _context.PlaybackHistoryEntries.Where(e => e.UserId == userId),
            recentSinceUtc,
            limit,
            cancellationToken);

    private static async Task<IReadOnlyList<TrackPlaysSummary>> ListMostPlayedTracksAsync(
        IQueryable<PlaybackHistoryEntry> entries,
        DateTimeOffset recentSinceUtc,
        int limit,
        CancellationToken cancellationToken)
        => await entries
        .AsNoTracking()
        .GroupBy(e => e.TrackId)
        .OrderByDescending(g => g.Count(e => e.PlayedAtUtc >= recentSinceUtc))
        .ThenByDescending(g => g.Count())
        .ThenByDescending(g => g.Max(e => e.PlayedAtUtc))
        .Take(limit)
        .Select(g => new TrackPlaysSummary(
            g.Key.Value,
            g.Count(e => e.PlayedAtUtc >= recentSinceUtc),
            g.Count()))
        .ToListAsync(cancellationToken);
}
