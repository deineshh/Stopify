using SpotifyClone.Shared.Kernel.IDs;

namespace SpotifyClone.Catalog.Domain.Aggregates.Lyrics;

public interface ILyricsSearchRepository
{
    Task<LyricsSearch?> GetByTrackIdAsync(
        TrackId trackId,
        CancellationToken cancellationToken = default);

    Task AddAsync(
        LyricsSearch search,
        CancellationToken cancellationToken = default);
}
