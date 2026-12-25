using SpotifyClone.Catalog.Application.Abstractions.Providers.Models;

namespace SpotifyClone.Catalog.Application.Abstractions.Providers;

/// <summary>Somewhere outside of the app that knows the lyrics of songs.</summary>
public interface ILyricsProvider
{
    /// <summary>The lyrics of a song, or <see langword="null"/> when the provider doesn't know them.</summary>
    /// <exception cref="LyricsProviderUnavailableException">The provider didn't answer, so nobody knows.</exception>
    Task<FoundLyrics?> FindAsync(
        SongToFind song,
        CancellationToken cancellationToken = default);
}
