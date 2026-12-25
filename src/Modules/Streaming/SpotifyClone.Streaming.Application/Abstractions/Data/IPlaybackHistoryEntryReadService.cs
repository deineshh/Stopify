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

    /// <summary>The ones of these IDs that there's an entry for already.</summary>
    Task<IReadOnlySet<PlaybackHistoryEntryId>> ListExistingIdsAsync(
        IReadOnlyCollection<PlaybackHistoryEntryId> ids,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// The albums, playlists and artists the user played from, each once, the last played first.
    /// Searches, radios, genres and moods are left out: those aren't things a user collects.
    /// </summary>
    Task<PagedList<RecentlyPlayedContextSummary>> ListRecentContextsAsync(
        UserId userId,
        PaginationParams pagination,
        CancellationToken cancellationToken = default);

    /// <summary>What each of these users has played last since then, the last played first.</summary>
    Task<IReadOnlyList<UserActivitySummary>> ListLastPlayedAsync(
        IReadOnlyCollection<UserId> userIds,
        DateTimeOffset sinceUtc,
        int limit,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// The tracks with the most plays since <paramref name="recentSinceUtc"/>, then the ones with
    /// the most plays ever. Looks at <paramref name="trackIds"/> only, or at every track without them.
    /// </summary>
    Task<IReadOnlyList<TrackPlaysSummary>> ListMostPlayedTracksAsync(
        IReadOnlyCollection<TrackId>? trackIds,
        DateTimeOffset recentSinceUtc,
        int limit,
        CancellationToken cancellationToken = default);

    /// <summary>The tracks a user has played, in the same order, with their own plays only.</summary>
    Task<IReadOnlyList<TrackPlaysSummary>> ListMostPlayedTracksByUserAsync(
        UserId userId,
        DateTimeOffset recentSinceUtc,
        int limit,
        CancellationToken cancellationToken = default);
}
