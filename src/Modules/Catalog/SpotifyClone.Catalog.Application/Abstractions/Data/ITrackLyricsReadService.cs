using SpotifyClone.Catalog.Application.Features.Lyrics.Queries;
using SpotifyClone.Shared.Kernel.IDs;

namespace SpotifyClone.Catalog.Application.Abstractions.Data;

public interface ITrackLyricsReadService
{
    Task<TrackLyricsDetails?> GetDetailsAsync(
        TrackId trackId,
        CancellationToken cancellationToken = default);
}
