using SpotifyClone.Shared.Kernel.IDs;

namespace SpotifyClone.Catalog.Domain.Aggregates.Lyrics;

public interface ITrackLyricsRepository
{
    Task<TrackLyrics?> GetByTrackIdAsync(
        TrackId trackId,
        CancellationToken cancellationToken = default);

    Task AddAsync(
        TrackLyrics lyrics,
        CancellationToken cancellationToken = default);

    Task DeleteAsync(
        TrackLyrics lyrics,
        CancellationToken cancellationToken = default);
}
