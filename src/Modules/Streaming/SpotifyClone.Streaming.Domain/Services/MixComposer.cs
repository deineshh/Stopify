using SpotifyClone.Shared.Kernel.IDs;

namespace SpotifyClone.Streaming.Domain.Services;

/// <summary>
/// Puts a mix made for one user together: songs they like, with ones they haven't heard yet
/// in between.
/// </summary>
public static class MixComposer
{
    /// <param name="favorites">Songs the user plays. They get at least half of the mix, if there are enough.</param>
    /// <param name="discoveries">Similar songs the user has never played.</param>
    /// <param name="length">How many tracks the mix has at most.</param>
    /// <param name="nextRandom">Random numbers from 0 (included) to 1 (not included).</param>
    public static IReadOnlyList<TrackId> Compose(
        IReadOnlyCollection<RadioCandidate> favorites,
        IReadOnlyCollection<RadioCandidate> discoveries,
        int length,
        Func<double> nextRandom)
    {
        ArgumentNullException.ThrowIfNull(favorites);
        ArgumentNullException.ThrowIfNull(discoveries);

        int newTracks = Math.Max(length / 2, length - favorites.Count);
        IReadOnlyList<TrackId> pickedDiscoveries = RadioMixer.Mix(discoveries, newTracks, nextRandom);
        IReadOnlyList<TrackId> pickedFavorites = RadioMixer.Mix(
            favorites, length - pickedDiscoveries.Count, nextRandom);

        HashSet<TrackId> picked = [.. pickedFavorites, .. pickedDiscoveries];

        return RadioMixer.Mix(
            favorites.Concat(discoveries).Where(c => picked.Contains(c.TrackId)), length, nextRandom);
    }
}
