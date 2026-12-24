using SpotifyClone.Shared.Kernel.IDs;
using SpotifyClone.Streaming.Domain.Aggregates.PlaybackHistoryEntries.ValueObjects;

namespace SpotifyClone.Streaming.Domain.Aggregates.PlaybackHistoryEntries;

public interface IPlaybackHistoryEntryRepository
{
    Task AddAsync(
        PlaybackHistoryEntry playbackHistoryEntry,
        CancellationToken cancellationToken = default);

    Task GetById(
        PlaybackHistoryEntryId id,
        CancellationToken cancellationToken = default);

    Task<IEnumerable<PlaybackHistoryEntry>> GetAllByUserAsync(
        UserId userId,
        CancellationToken cancellationToken = default);

    Task DeleteAllAsync(
        IEnumerable<PlaybackHistoryEntry> playbackHistoryEntries,
        CancellationToken cancellationToken = default);
}
