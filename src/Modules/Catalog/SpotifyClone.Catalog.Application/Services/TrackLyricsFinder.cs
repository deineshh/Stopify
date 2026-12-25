using SpotifyClone.Catalog.Application.Abstractions.Data;
using SpotifyClone.Catalog.Application.Abstractions.Providers;
using SpotifyClone.Catalog.Application.Abstractions.Providers.Models;
using SpotifyClone.Catalog.Application.Features.Albums.Queries;
using SpotifyClone.Catalog.Application.Features.Tracks.Queries;
using SpotifyClone.Shared.Kernel.IDs;

namespace SpotifyClone.Catalog.Application.Services;

/// <summary>Asks the lyrics provider about a track.</summary>
public sealed class TrackLyricsFinder(
    ILyricsProvider lyricsProvider,
    IAlbumReadService albumReadService)
{
    private readonly ILyricsProvider _lyricsProvider = lyricsProvider;
    private readonly IAlbumReadService _albumReadService = albumReadService;

    /// <exception cref="LyricsProviderUnavailableException">The provider didn't answer.</exception>
    public async Task<FoundLyrics?> FindAsync(
        TrackDetails track,
        CancellationToken cancellationToken = default)
    {
        AlbumSummary? album = await _albumReadService.GetSummaryByTrackId(
            TrackId.From(track.Id),
            cancellationToken);

        return await _lyricsProvider.FindAsync(
            new SongToFind(
                track.Title,
                [.. track.MainArtists.Select(a => a.Name)],
                album?.Title,
                track.Duration),
            cancellationToken);
    }
}
