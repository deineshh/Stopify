using SpotifyClone.Catalog.Application.Features.Lyrics.Queries;
using SpotifyClone.Shared.Kernel.IDs;

namespace SpotifyClone.Catalog.Application.Abstractions.Data;

public interface ITrackLyricsReadService
{
    Task<TrackLyricsDetails?> GetDetailsAsync(
        TrackId trackId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Released tracks without lyrics whose lyrics weren't looked for yet, or not for long enough.
    /// The last released first.
    /// </summary>
    Task<IReadOnlyList<Guid>> ListTracksToSearchAsync(
        int limit,
        CancellationToken cancellationToken = default);
}
