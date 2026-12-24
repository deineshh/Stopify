using System.Security.Cryptography;
using SpotifyClone.Shared.BuildingBlocks.Domain.Primitives;
using SpotifyClone.Shared.Kernel.IDs;
using SpotifyClone.Streaming.Domain.Aggregates.PlaybackSessions.Enums;
using SpotifyClone.Streaming.Domain.Aggregates.PlaybackSessions.ValueObjects;

namespace SpotifyClone.Streaming.Domain.Aggregates.PlaybackSessions.Entities;

/// <summary>
/// What plays after the current track.
/// <list type="bullet">
/// <item><see cref="QueuedTracks"/>: songs the user added ("Add to queue"), played first, in the order added.</item>
/// <item><see cref="CurrentTracks"/>: the rest of the context (album, playlist…), in play order (shuffled or not).</item>
/// <item><see cref="PreviousTracks"/>: the history, most recent last.</item>
/// <item><see cref="OriginalTracks"/>: the context in its own order (used by repeat All and Shuffle off).</item>
/// </list>
/// </summary>
public sealed class PlaybackQueue : Entity<PlaybackQueueId, Guid>
{
    private readonly List<TrackId> _queuedTracks = [];
    private readonly List<TrackId> _currentTracks = [];
    private readonly List<TrackId> _previousTracks = [];
    private readonly List<TrackId> _originalTracks = [];

    public IReadOnlyList<TrackId> QueuedTracks => _queuedTracks.AsReadOnly();
    public IReadOnlyList<TrackId> CurrentTracks => _currentTracks.AsReadOnly();
    public IReadOnlyList<TrackId> PreviousTracks => _previousTracks.AsReadOnly();
    public IReadOnlyList<TrackId> OriginalTracks => _originalTracks.AsReadOnly();

    /// <summary>Everything that plays next, in order: the user's queue, then the context.</summary>
    public IReadOnlyList<TrackId> UpcomingTracks => [.. _queuedTracks, .. _currentTracks];

    public bool IsCurrentTracksEmpty => _queuedTracks.Count <= 0 && _currentTracks.Count <= 0;
    public bool IsPreviousTracksEmpty => _previousTracks.Count <= 0;

    /// <summary>Restores a queue exactly as it was saved.</summary>
    internal PlaybackQueue(
        PlaybackQueueId id,
        IEnumerable<TrackId> queuedTracks,
        IEnumerable<TrackId> currentTracks,
        IEnumerable<TrackId> previousTracks,
        IEnumerable<TrackId> originalTracks)
        : base(id)
    {
        _queuedTracks.AddRange(queuedTracks);
        _currentTracks.AddRange(currentTracks);
        _previousTracks.AddRange(previousTracks);
        _originalTracks.AddRange(originalTracks);
    }

    /// <summary>
    /// Plays a new context. Returns the track that plays first: the requested one, or with no
    /// request the first track (or a random one when shuffled). The user's own queue is kept.
    /// </summary>
    internal TrackId Replace(IReadOnlyList<TrackId> tracks, TrackId? startTrackId, bool isShuffled)
    {
        if (tracks.Count <= 0)
        {
            throw new ArgumentException("A playback queue needs at least one track.", nameof(tracks));
        }

        _currentTracks.Clear();
        _previousTracks.Clear();
        _originalTracks.Clear();
        _originalTracks.AddRange(tracks);

        TrackId start = startTrackId
            ?? (isShuffled ? tracks[RandomNumberGenerator.GetInt32(tracks.Count)] : tracks[0]);

        if (isShuffled)
        {
            List<TrackId> rest = [.. tracks];
            rest.Remove(start);
            _currentTracks.AddRange(rest);
            Shuffle();
        }
        else
        {
            int startIndex = _originalTracks.IndexOf(start);
            _currentTracks.AddRange(startIndex > -1 ? tracks.Skip(startIndex + 1) : tracks);
        }

        return start;
    }

    /// <summary>"Add to queue": plays after the songs already queued, before the rest of the context.</summary>
    internal void Enqueue(TrackId trackId)
    {
        if (!_queuedTracks.Contains(trackId))
        {
            _queuedTracks.Add(trackId);
        }
    }

    /// <summary>Puts a track back in front of what plays next (going to the previous song).</summary>
    internal void ReturnToFront(TrackId trackId)
    {
        if (_originalTracks.Contains(trackId))
        {
            _currentTracks.Insert(0, trackId);
        }
        else
        {
            // Not from the context, so the user queued it: keep it in the user's queue.
            _queuedTracks.Insert(0, trackId);
        }
    }

    /// <summary>
    /// The next track, or null at the end of the queue with repeat off. Any repeat mode starts
    /// the context over when it runs out (repeat one only repeats when a song ends by itself).
    /// </summary>
    internal TrackId? PopNext(PlaybackRepeatMode repeatMode, bool isShuffled)
    {
        if (_queuedTracks.Count > 0)
        {
            TrackId queued = _queuedTracks[0];
            _queuedTracks.RemoveAt(0);
            return queued;
        }

        if (_currentTracks.Count <= 0)
        {
            if (repeatMode == PlaybackRepeatMode.Off || _originalTracks.Count <= 0)
            {
                return null;
            }

            _currentTracks.AddRange(_originalTracks);
            if (isShuffled)
            {
                Shuffle();
            }
        }

        TrackId nextTrack = _currentTracks[0];
        _currentTracks.RemoveAt(0);

        return nextTrack;
    }

    /// <summary>
    /// Takes a track that plays later out of the queue and drops what would play before it, or
    /// returns false when it isn't there. Songs the user queued stay when the track is from the context.
    /// </summary>
    internal bool PopUntil(TrackId trackId)
    {
        List<TrackId> tracks = _queuedTracks.Contains(trackId) ? _queuedTracks : _currentTracks;
        int index = tracks.IndexOf(trackId);
        if (index < 0)
        {
            return false;
        }

        tracks.RemoveRange(0, index + 1);
        return true;
    }

    internal void PushToPrevious(TrackId finishedTrackId)
    {
        _previousTracks.Remove(finishedTrackId);
        _previousTracks.Add(finishedTrackId);
    }

    /// <summary>The most recent track in the history that isn't <paramref name="currentTrackId"/>, or null when there is none.</summary>
    internal TrackId? PopPrevious(TrackId? currentTrackId)
    {
        while (_previousTracks.Count > 0)
        {
            TrackId previousTrack = _previousTracks[^1];
            _previousTracks.RemoveAt(_previousTracks.Count - 1);

            if (previousTrack != currentTrackId)
            {
                return previousTrack;
            }
        }

        return null;
    }

    /// <summary>Removes a track from the queue (and from the context, so repeat All doesn't bring it back).</summary>
    internal bool Delete(TrackId trackId)
    {
        bool deletedFromQueuedTracks = _queuedTracks.Remove(trackId);
        bool deletedFromCurrentTracks = _currentTracks.Remove(trackId);
        bool deletedFromPreviousTracks = _previousTracks.Remove(trackId);
        bool deletedFromOriginalTracks = _originalTracks.Remove(trackId);

        return deletedFromQueuedTracks
            || deletedFromCurrentTracks
            || deletedFromPreviousTracks
            || deletedFromOriginalTracks;
    }

    internal void Clear()
    {
        _queuedTracks.Clear();
        _currentTracks.Clear();
        _previousTracks.Clear();
        _originalTracks.Clear();
    }

    /// <summary>Shuffles the rest of the context. The user's queue keeps its order.</summary>
    internal void Shuffle()
    {
        int n = _currentTracks.Count;
        while (n > 1)
        {
            n--;
            int k = RandomNumberGenerator.GetInt32(n + 1);
            (_currentTracks[k], _currentTracks[n]) = (_currentTracks[n], _currentTracks[k]);
        }
    }

    /// <summary>Puts the rest of the context back in its own order. The user's queue is untouched.</summary>
    internal void ShuffleOff()
    {
        List<TrackId> remaining = [.. _currentTracks];
        var inOrder = new List<TrackId>(remaining.Count);
        foreach (TrackId track in _originalTracks)
        {
            if (remaining.Remove(track))
            {
                inOrder.Add(track);
            }
        }

        // Anything left wasn't in the context's list (it shouldn't happen): keep it at the end.
        inOrder.AddRange(remaining);

        _currentTracks.Clear();
        _currentTracks.AddRange(inOrder);
    }

    private PlaybackQueue()
    {
    }
}
