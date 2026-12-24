using SpotifyClone.Shared.Kernel.IDs;

namespace SpotifyClone.Streaming.Domain.Services;

/// <summary>
/// Puts a radio together: mostly songs similar to the one it's made from, popular ones a bit
/// more often, a different mix every time.
/// </summary>
public static class RadioMixer
{
    /// <param name="candidates">What the radio can play.</param>
    /// <param name="length">How many tracks it plays at most.</param>
    /// <param name="nextRandom">Random numbers from 0 (included) to 1 (not included).</param>
    public static IReadOnlyList<TrackId> Mix(
        IEnumerable<RadioCandidate> candidates,
        int length,
        Func<double> nextRandom)
    {
        ArgumentNullException.ThrowIfNull(candidates);
        ArgumentNullException.ThrowIfNull(nextRandom);

        // A weighted shuffle: a track with twice the weight is twice as likely to come first.
        var picked = candidates
            .Select(c => (Candidate: c, Order: Math.Log(1 - nextRandom()) / Weigh(c)))
            .OrderBy(x => x.Candidate.IsJustHeard)
            .ThenByDescending(x => x.Order)
            .Take(length)
            .Select(x => x.Candidate)
            .ToList();

        return SeparateArtists(picked);
    }

    private static double Weigh(RadioCandidate candidate)
        => Math.Pow(1 + candidate.Similarity, 2) * (1 + Math.Log2(1 + candidate.Plays));

    /// <summary>Keeps the order, but plays two songs of an artist in a row only when it has to.</summary>
    private static List<TrackId> SeparateArtists(List<RadioCandidate> tracks)
    {
        var ordered = new List<TrackId>(tracks.Count);
        Guid? lastArtistId = null;

        while (tracks.Count > 0)
        {
            int index = Math.Max(0, tracks.FindIndex(t => t.ArtistId != lastArtistId && t.IsJustHeard == tracks[0].IsJustHeard));
            RadioCandidate next = tracks[index];
            tracks.RemoveAt(index);

            ordered.Add(next.TrackId);
            lastArtistId = next.ArtistId;
        }

        return ordered;
    }
}
