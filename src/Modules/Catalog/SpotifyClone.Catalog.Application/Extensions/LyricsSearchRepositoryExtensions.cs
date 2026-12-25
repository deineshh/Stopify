using SpotifyClone.Catalog.Domain.Aggregates.Lyrics;
using SpotifyClone.Shared.Kernel.IDs;

namespace SpotifyClone.Catalog.Application.Extensions;

internal static class LyricsSearchRepositoryExtensions
{
    public static async Task<LyricsSearch> GetOrAddAsync(
        this ILyricsSearchRepository searches,
        TrackId trackId,
        CancellationToken cancellationToken = default)
    {
        LyricsSearch? search = await searches.GetByTrackIdAsync(trackId, cancellationToken);
        if (search is null)
        {
            search = LyricsSearch.Create(trackId);
            await searches.AddAsync(search, cancellationToken);
        }

        return search;
    }
}
