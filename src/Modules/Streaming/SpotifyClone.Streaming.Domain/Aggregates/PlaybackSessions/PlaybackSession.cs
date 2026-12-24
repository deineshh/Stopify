using SpotifyClone.Shared.BuildingBlocks.Domain.Extensions;
using SpotifyClone.Shared.BuildingBlocks.Domain.Primitives;
using SpotifyClone.Shared.Kernel.IDs;
using SpotifyClone.Streaming.Domain.Aggregates.PlaybackSessions.Entities;
using SpotifyClone.Streaming.Domain.Aggregates.PlaybackSessions.Enums;
using SpotifyClone.Streaming.Domain.Aggregates.PlaybackSessions.Events;
using SpotifyClone.Streaming.Domain.Aggregates.PlaybackSessions.Exceptions;
using SpotifyClone.Streaming.Domain.Aggregates.PlaybackSessions.ValueObjects;
using SpotifyClone.Streaming.Domain.ValueObjects;

namespace SpotifyClone.Streaming.Domain.Aggregates.PlaybackSessions;

public sealed class PlaybackSession
    : AggregateRoot<PlaybackSessionId, Guid>
{
    /// <summary>A track counts as played (in the history, in what's popular) after this much listening.</summary>
    private const int CountsAsPlayedMs = 30_000;

    /// <summary>Players report their position every 10 seconds; one quiet for longer has stopped.</summary>
    private static readonly TimeSpan _maxSilence = TimeSpan.FromSeconds(15);

    public UserId UserId { get; private set; } = null!;
    public TrackId? TrackId { get; private set; }
    public DeviceId DeviceId { get; private set; } = null!;
    public PlaybackContext Context { get; private set; } = null!;
    public int CurrentPositionMs { get; private set; }
    public bool IsPlaying { get; private set; }
    public bool IsShuffled { get; private set; }
    public PlaybackRepeatMode RepeatMode { get; private set; }
    public DateTimeOffset UpdatedAtUtc { get; private set; }

    /// <summary>How long the current track has been listened to since it started.</summary>
    public int ListenedMs { get; private set; }

    public PlaybackQueue Queue { get; private set; } = null!;

    public static PlaybackSession Create(
        PlaybackSessionId id,
        UserId userId,
        TrackId? startTrackId,
        DeviceId deviceId,
        PlaybackContext context,
        DateTimeOffset nowUtc,
        IEnumerable<TrackId> tracks)
    {
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(userId);
        ArgumentNullException.ThrowIfNull(deviceId);
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(tracks);

        var trackList = tracks.ToList();
        if (trackList.Count <= 0)
        {
            throw new EmptyPlaybackQueueDomainException(
                "Playback Queue must have at least one track.");
        }

        var queue = new PlaybackQueue(PlaybackQueueId.New(), [], [], [], []);
        TrackId firstTrackId = queue.Replace(trackList, startTrackId, isShuffled: false);

        var session = new PlaybackSession(
            id, userId, firstTrackId, deviceId, context, 0, true, false,
            PlaybackRepeatMode.Off,
            nowUtc.ToUniversalTime(),
            listenedMs: 0,
            queue);
        session.MarkAsChanged();

        return session;
    }

    public void StartNewPlayback(
        TrackId? startTrackId,
        DeviceId deviceId,
        PlaybackContext context,
        DateTimeOffset nowUtc,
        int? positionMs,
        IEnumerable<TrackId> tracks)
    {
        ArgumentNullException.ThrowIfNull(deviceId);
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(tracks);

        if (positionMs is not null && positionMs < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(positionMs), "Playback position must be a positive value.");
        }

        var trackList = tracks.ToList();
        if (trackList.Count <= 0)
        {
            throw new EmptyPlaybackQueueDomainException(
                "Playback Queue must have at least one track.");
        }

        AddListeningTime(nowUtc);

        TrackId = Queue.Replace(trackList, startTrackId, IsShuffled);
        DeviceId = deviceId;
        Context = context;
        CurrentPositionMs = positionMs ?? 0;
        IsPlaying = true;
        UpdatedAtUtc = nowUtc.ToUniversalTime();
        ListenedMs = 0;
        MarkAsChanged();
    }

    public void Resume(DeviceId deviceId)
    {
        TryTransferTo(deviceId);

        if (IsPlaying)
        {
            return;
        }

        IsPlaying = true;
        UpdatedAtUtc = DateTimeOffset.UtcNow.ToUniversalTime();
        MarkAsChanged();
    }

    public void Pause(DeviceId deviceId)
    {
        TryTransferTo(deviceId);

        if (!IsPlaying)
        {
            return;
        }

        AddListeningTime(DateTimeOffset.UtcNow);

        IsPlaying = false;
        UpdatedAtUtc = DateTimeOffset.UtcNow.ToUniversalTime();
        MarkAsChanged();
    }

    /// <summary>
    /// Goes on playing on a device from where the song is now: the last known position plus the
    /// time it has been playing since.
    /// </summary>
    public void TransferTo(DeviceId deviceId, DateTimeOffset nowUtc)
    {
        ArgumentNullException.ThrowIfNull(deviceId);

        CurrentPositionMs += GetMsPlayedSinceUpdate(nowUtc);
        AddListeningTime(nowUtc);

        DeviceId = deviceId;
        IsPlaying = true;
        UpdatedAtUtc = nowUtc.ToUniversalTime();
        MarkAsChanged();
    }

    public void SyncPosition(int positionMs, DeviceId deviceId)
    {
        if (DeviceId != deviceId)
        {
            return;
        }

        AddListeningTime(DateTimeOffset.UtcNow, positionMs);

        CurrentPositionMs = positionMs;
        UpdatedAtUtc = DateTimeOffset.UtcNow;
    }

    public void SeekTo(int positionMs, DeviceId deviceId)
    {
        if (DeviceId != deviceId)
        {
            throw new InvalidDeviceDomainException("You can't seek on this device now.");
        }

        AddListeningTime(DateTimeOffset.UtcNow);

        CurrentPositionMs = positionMs;
        UpdatedAtUtc = DateTimeOffset.UtcNow;
        MarkAsChanged();

        // Starting the track over can count again.
        if (positionMs == 0)
        {
            ListenedMs = 0;
        }
    }

    /// <summary>
    /// Moves to the next track and returns true. At the end of the queue (repeat off) it stays on
    /// the last track, stopped at its start, and returns false. With repeat one, pressing Next
    /// still moves on; repeating the song when it ends is up to the player.
    /// </summary>
    public bool SkipToNext(DeviceId deviceId)
    {
        if (DeviceId != deviceId)
        {
            throw new InvalidDeviceDomainException("You can't skip to next track on this device now.");
        }

        TrackId? nextTrack = Queue.PopNext(RepeatMode, IsShuffled);
        if (nextTrack is null)
        {
            Stop();
            return false;
        }

        if (TrackId is not null)
        {
            Queue.PushToPrevious(TrackId);
        }

        SkipTo(nextTrack);
        return true;
    }

    /// <summary>
    /// Jumps ahead to a track in the queue, skipping what's before it. Returns false when the
    /// queue doesn't have it.
    /// </summary>
    public bool SkipAheadTo(TrackId trackId, DeviceId deviceId)
    {
        ArgumentNullException.ThrowIfNull(trackId);

        if (DeviceId != deviceId)
        {
            throw new InvalidDeviceDomainException("You can't skip to another track on this device now.");
        }

        if (!Queue.PopUntil(trackId))
        {
            return false;
        }

        if (TrackId is not null)
        {
            Queue.PushToPrevious(TrackId);
        }

        SkipTo(trackId);
        return true;
    }

    /// <summary>
    /// Moves to the previous track and returns true. With no history it restarts the current
    /// track instead and returns false.
    /// </summary>
    public bool SkipToPrevious(DeviceId deviceId)
    {
        if (DeviceId != deviceId)
        {
            throw new InvalidDeviceDomainException("You can't skip to previous track on this device now.");
        }

        TrackId? previousTrack = Queue.PopPrevious(TrackId);
        if (previousTrack is null)
        {
            SeekTo(0, deviceId);
            return false;
        }

        if (TrackId is not null)
        {
            Queue.ReturnToFront(TrackId);
        }

        SkipTo(previousTrack);
        return true;
    }

    public void ToggleShuffle(DeviceId deviceId)
    {
        if (DeviceId != deviceId)
        {
            throw new InvalidDeviceDomainException("You can't toggle Shuffle on this device now.");
        }

        if (IsShuffled)
        {
            Queue.ShuffleOff();
        }
        else
        {
            Queue.Shuffle();
        }

        IsShuffled = !IsShuffled;
        MarkAsChanged();
    }

    public void ToggleRepeatMode(DeviceId deviceId)
    {
        if (DeviceId != deviceId)
        {
            throw new InvalidDeviceDomainException("You can't toggle Repeat mode on this device now.");
        }

        RepeatMode = RepeatMode.Next();
        MarkAsChanged();
    }

    public void AddTrackToQueue(TrackId trackId)
        => AddTracksToQueue([trackId]);

    public void AddTracksToQueue(IEnumerable<TrackId> trackIds)
    {
        ArgumentNullException.ThrowIfNull(trackIds);

        foreach (TrackId trackId in trackIds)
        {
            Queue.Enqueue(trackId);
        }

        RaiseDomainEvent(new PlaybackQueueChangedDomainEvent(UserId));
    }

    public bool RemoveTrackFromQueue(TrackId trackId)
    {
        if (!Queue.Delete(trackId))
        {
            return false;
        }

        RaiseDomainEvent(new PlaybackQueueChangedDomainEvent(UserId));
        return true;
    }

    /// <summary>Stops on the current track (back at its start), e.g. when nothing playable is left.</summary>
    public void Stop()
    {
        AddListeningTime(DateTimeOffset.UtcNow);

        CurrentPositionMs = 0;
        IsPlaying = false;
        UpdatedAtUtc = DateTimeOffset.UtcNow;
        ListenedMs = 0;
        MarkAsChanged();
    }

    internal void SkipTo(TrackId trackId)
    {
        AddListeningTime(DateTimeOffset.UtcNow);

        TrackId = trackId;
        CurrentPositionMs = 0;
        IsPlaying = true;
        UpdatedAtUtc = DateTimeOffset.UtcNow;
        ListenedMs = 0;
        MarkAsChanged();
    }

    /// <summary>Call it before anything else changes: it's about the track that has been playing until now.</summary>
    /// <param name="positionMs">
    /// Where the player says it is. It's believed even after a long silence (a phone with its screen
    /// off reports less often), but skipping ahead isn't listening.
    /// </param>
    private void AddListeningTime(DateTimeOffset nowUtc, int? positionMs = null)
    {
        if (TrackId is null || !IsPlaying)
        {
            return;
        }

        int listenedMs = positionMs is null
            ? GetMsPlayedSinceUpdate(nowUtc)
            : Math.Clamp(
                positionMs.Value - CurrentPositionMs,
                0,
                Math.Max(0, (int)(nowUtc - UpdatedAtUtc).TotalMilliseconds));

        bool hasCounted = ListenedMs >= CountsAsPlayedMs;
        ListenedMs += listenedMs;

        if (!hasCounted && ListenedMs >= CountsAsPlayedMs)
        {
            RaiseDomainEvent(new TrackPlayedDomainEvent(UserId, TrackId, Context, nowUtc.ToUniversalTime()));
        }
    }

    private int GetMsPlayedSinceUpdate(DateTimeOffset nowUtc)
    {
        TimeSpan sinceUpdate = nowUtc - UpdatedAtUtc;

        return IsPlaying && sinceUpdate > TimeSpan.Zero && sinceUpdate <= _maxSilence
            ? (int)sinceUpdate.TotalMilliseconds
            : 0;
    }

    private void TryTransferTo(DeviceId deviceId)
    {
        if (DeviceId == deviceId)
        {
            return;
        }

        DeviceId = deviceId;
        UpdatedAtUtc = DateTimeOffset.UtcNow.ToUniversalTime();
        MarkAsChanged();
    }

    /// <summary>The user's other devices show what plays, so they get to know. Once is enough.</summary>
    private void MarkAsChanged()
    {
        if (!DomainEvents.OfType<PlaybackChangedDomainEvent>().Any())
        {
            RaiseDomainEvent(new PlaybackChangedDomainEvent(UserId, DeviceId));
        }
    }

    public PlaybackSessionSnapshot ToSnapshot()
        => new(
            Id.Value,
            UserId.Value,
            TrackId?.Value,
            DeviceId.Value,
            Context.Type,
            Context.ExternalId,
            CurrentPositionMs,
            IsPlaying,
            IsShuffled,
            (int)RepeatMode,
            UpdatedAtUtc,
            Queue.CurrentTracks.Select(t => t.Value),
            Queue.PreviousTracks.Select(t => t.Value),
            Queue.OriginalTracks.Select(t => t.Value),
            Queue.QueuedTracks.Select(t => t.Value),
            ListenedMs);

    public static PlaybackSession FromSnapshot(PlaybackSessionSnapshot snapshot)
        => new PlaybackSession(
            PlaybackSessionId.From(snapshot.Id),
            UserId.From(snapshot.UserId),
            snapshot.TrackId is null ? null : TrackId.From(snapshot.TrackId.Value),
            DeviceId.From(snapshot.DeviceId),
            PlaybackContext.From(snapshot.ContextType, snapshot.ContextExternalId),
            snapshot.CurrentPositionMs,
            snapshot.IsPlaying,
            snapshot.IsShuffled,
            (PlaybackRepeatMode)snapshot.RepeatMode,
            snapshot.UpdatedAtUtc,
            snapshot.ListenedMs,
            new PlaybackQueue(
                PlaybackQueueId.New(),
                (snapshot.UserQueue ?? []).Select(t => TrackId.From(t)),
                snapshot.CurrentQueue.Select(t => TrackId.From(t)),
                snapshot.PreviousQueue.Select(t => TrackId.From(t)),
                snapshot.OriginalQueue.Select(t => TrackId.From(t))));

    private PlaybackSession(
        PlaybackSessionId id, UserId userId, TrackId? trackId, DeviceId deviceId, PlaybackContext context,
        int currentPositionMs, bool isPlaying, bool isShuffled, PlaybackRepeatMode repeatMode,
        DateTimeOffset updatedAtUtc, int listenedMs, PlaybackQueue queue)
        : base(id)
    {
        UserId = userId;
        TrackId = trackId;
        DeviceId = deviceId;
        Context = context;
        CurrentPositionMs = currentPositionMs;
        IsPlaying = isPlaying;
        IsShuffled = isShuffled;
        RepeatMode = repeatMode;
        UpdatedAtUtc = updatedAtUtc;
        ListenedMs = listenedMs;
        Queue = queue;
    }

    private PlaybackSession()
    {
    }
}
