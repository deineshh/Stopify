using SpotifyClone.Shared.BuildingBlocks.Domain.Primitives;
using SpotifyClone.Shared.Kernel.IDs;

namespace SpotifyClone.Catalog.Domain.Aggregates.Lyrics;

/// <summary>
/// What the automatic search for a track's lyrics remembers, with the track's ID: when to look
/// again, or that it shouldn't.
/// </summary>
public sealed class LyricsSearch : AggregateRoot<TrackId, Guid>
{
    /// <summary>New songs often get their lyrics within days, so the first waits are the short ones.</summary>
    private static readonly TimeSpan[] _waits =
        [TimeSpan.FromDays(1), TimeSpan.FromDays(7), TimeSpan.FromDays(30)];

    private static readonly TimeSpan _postponement = TimeSpan.FromHours(1);

    /// <summary>How often nothing was found.</summary>
    public int Attempts { get; private set; }

    /// <summary>When to look again; <see langword="null"/> for never.</summary>
    public DateTimeOffset? NextAttemptAt { get; private set; }

    /// <summary>Nothing was looked for yet, so the first attempt can be made right away.</summary>
    public static LyricsSearch Create(TrackId trackId)
    {
        ArgumentNullException.ThrowIfNull(trackId);

        return new LyricsSearch(trackId);
    }

    /// <summary>Nobody has the lyrics yet: every time it takes longer until the next attempt.</summary>
    public void MarkAsNotFound()
    {
        NextAttemptAt = DateTimeOffset.UtcNow + _waits[Math.Min(Attempts, _waits.Length - 1)];
        Attempts++;
    }

    /// <summary>The attempt couldn't be made, so it doesn't count.</summary>
    public void Postpone()
        => NextAttemptAt = DateTimeOffset.UtcNow + _postponement;

    /// <summary>The track has no lyrics to find, or a person took away the ones it had.</summary>
    public void Stop()
        => NextAttemptAt = null;

    /// <summary>The track's details changed, which can make its lyrics turn up. Has no effect once stopped.</summary>
    public void Restart()
    {
        if (NextAttemptAt is null)
        {
            return;
        }

        Attempts = 0;
        NextAttemptAt = DateTimeOffset.UtcNow;
    }

    private LyricsSearch(TrackId trackId)
        : base(trackId)
        => NextAttemptAt = CreatedAtUtc;

    private LyricsSearch()
    {
    }
}
