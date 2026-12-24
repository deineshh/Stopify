using SpotifyClone.Shared.BuildingBlocks.Application.Pagination;
using SpotifyClone.Shared.Kernel.IDs;
using SpotifyClone.Streaming.Application.Features.Playback.Queries;
using SpotifyClone.Streaming.Domain.Aggregates.PlaybackHistoryEntries.ValueObjects;

namespace SpotifyClone.Streaming.Application.Abstractions.Data;

public interface IPlaybackHistoryEntryReadService
{
    Task<PlaybackHistoryEntryDetails?> GetDetailsAsync(
        PlaybackHistoryEntryId id,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// The albums and playlists the user played from, each once, the last played first.
    /// Searches are left out: there is nothing to go back to.
    /// </summary>
    Task<PagedList<RecentlyPlayedContextSummary>> ListRecentContextsAsync(
        UserId userId,
        PaginationParams pagination,
        CancellationToken cancellationToken = default);
}
