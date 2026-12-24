using FluentAssertions;
using SpotifyClone.Shared.Kernel.IDs;
using SpotifyClone.Streaming.Domain.Aggregates.PlaybackSessions;
using SpotifyClone.Streaming.Domain.Aggregates.PlaybackSessions.Enums;
using SpotifyClone.Streaming.Domain.Aggregates.PlaybackSessions.Events;
using SpotifyClone.Streaming.Domain.Aggregates.PlaybackSessions.Exceptions;
using SpotifyClone.Streaming.Domain.Aggregates.PlaybackSessions.ValueObjects;
using SpotifyClone.Streaming.Domain.ValueObjects;

namespace SpotifyClone.Streaming.Domain.Tests.Aggregates.PlaybackSessions;

public sealed class PlaybackSessionTests
{
    private readonly DeviceId _deviceId = DeviceId.New();
    private readonly PlaybackContext _context = PlaybackContext.Album(Guid.NewGuid());
    private readonly TrackId _first = TrackId.New();
    private readonly TrackId _second = TrackId.New();
    private readonly TrackId _third = TrackId.New();

    [Fact]
    public void Create_Should_PlayFirstTrack_When_NoStartTrackIsGiven()
    {
        // Act
        PlaybackSession session = CreateSession();

        // Assert
        session.TrackId.Should().Be(_first);
        session.IsPlaying.Should().BeTrue();
        session.Queue.UpcomingTracks.Should().Equal(_second, _third);
        session.DomainEvents.Should().ContainSingle()
            .Which.Should().BeOfType<NewPlaybackStartedDomainEvent>()
            .Which.TrackId.Should().Be(_first);
    }

    [Fact]
    public void Create_Should_PlayOnFromStartTrack_When_StartTrackIsGiven()
    {
        // Act
        PlaybackSession session = CreateSession(startTrackId: _second);

        // Assert
        session.TrackId.Should().Be(_second);
        session.Queue.UpcomingTracks.Should().Equal(_third);
    }

    [Fact]
    public void Create_Should_ThrowException_When_ThereAreNoTracks()
    {
        // Act
        Action act = () => PlaybackSession.Create(
            PlaybackSessionId.New(), UserId.New(), null, _deviceId, _context, DateTimeOffset.UtcNow, []);

        // Assert
        act.Should().Throw<EmptyPlaybackQueueDomainException>();
    }

    [Fact]
    public void StartNewPlayback_Should_KeepWhatUserQueued()
    {
        // Arrange
        PlaybackSession session = CreateSession();
        var queued = TrackId.New();
        var other = TrackId.New();
        session.AddTrackToQueue(queued);

        // Act
        session.StartNewPlayback(
            null, _deviceId, PlaybackContext.Artist(Guid.NewGuid()), DateTimeOffset.UtcNow, null, [other, _first]);

        // Assert
        session.TrackId.Should().Be(other);
        session.Context.Type.Should().Be(PlaybackContext.ArtistType);
        session.Queue.UpcomingTracks.Should().Equal(queued, _first);
    }

    [Fact]
    public void SkipToNext_Should_PlayQueuedTrackBeforeRestOfContext()
    {
        // Arrange
        PlaybackSession session = CreateSession();
        var queued = TrackId.New();
        session.AddTrackToQueue(queued);

        // Act
        bool moved = session.SkipToNext(_deviceId);

        // Assert
        moved.Should().BeTrue();
        session.TrackId.Should().Be(queued);
        session.Queue.UpcomingTracks.Should().Equal(_second, _third);
    }

    [Fact]
    public void SkipToNext_Should_StopOnLastTrack_When_QueueRunsOut()
    {
        // Arrange
        PlaybackSession session = CreateSession(startTrackId: _third);

        // Act
        bool moved = session.SkipToNext(_deviceId);

        // Assert
        moved.Should().BeFalse();
        session.TrackId.Should().Be(_third);
        session.IsPlaying.Should().BeFalse();
    }

    [Fact]
    public void SkipToNext_Should_StartContextOver_When_RepeatIsOn()
    {
        // Arrange
        PlaybackSession session = CreateSession(startTrackId: _third);
        session.ToggleRepeatMode(_deviceId);

        // Act
        bool moved = session.SkipToNext(_deviceId);

        // Assert
        session.RepeatMode.Should().Be(PlaybackRepeatMode.All);
        moved.Should().BeTrue();
        session.TrackId.Should().Be(_first);
    }

    [Fact]
    public void SkipAheadTo_Should_DropSkippedTracks_And_KeepWhatUserQueued()
    {
        // Arrange
        PlaybackSession session = CreateSession();
        var queued = TrackId.New();
        session.AddTrackToQueue(queued);

        // Act
        bool moved = session.SkipAheadTo(_third, _deviceId);

        // Assert
        moved.Should().BeTrue();
        session.TrackId.Should().Be(_third);
        session.Queue.UpcomingTracks.Should().Equal(queued);
        session.Queue.PreviousTracks.Should().Equal(_first);
        session.DomainEvents.OfType<NewPlaybackStartedDomainEvent>().Last().TrackId.Should().Be(_third);
    }

    [Fact]
    public void SkipAheadTo_Should_PlayQueuedTrack_And_KeepContext()
    {
        // Arrange
        PlaybackSession session = CreateSession();
        var skipped = TrackId.New();
        var queued = TrackId.New();
        session.AddTrackToQueue(skipped);
        session.AddTrackToQueue(queued);

        // Act
        session.SkipAheadTo(queued, _deviceId);

        // Assert
        session.TrackId.Should().Be(queued);
        session.Queue.UpcomingTracks.Should().Equal(_second, _third);
    }

    [Fact]
    public void SkipAheadTo_Should_ChangeNothing_When_TrackIsNotInQueue()
    {
        // Arrange
        PlaybackSession session = CreateSession();

        // Act
        bool moved = session.SkipAheadTo(TrackId.New(), _deviceId);

        // Assert
        moved.Should().BeFalse();
        session.TrackId.Should().Be(_first);
        session.Queue.UpcomingTracks.Should().Equal(_second, _third);
    }

    [Fact]
    public void SkipToPrevious_Should_GoBack_And_KeepCurrentTrackNext()
    {
        // Arrange
        PlaybackSession session = CreateSession();
        session.SkipToNext(_deviceId);

        // Act
        bool moved = session.SkipToPrevious(_deviceId);

        // Assert
        moved.Should().BeTrue();
        session.TrackId.Should().Be(_first);
        session.Queue.UpcomingTracks.Should().Equal(_second, _third);
    }

    [Fact]
    public void ToggleShuffle_Should_PutContextBackInOrder_When_TurnedOff()
    {
        // Arrange
        PlaybackSession session = CreateSession();

        // Act
        session.ToggleShuffle(_deviceId);
        bool wasShuffled = session.IsShuffled;
        session.ToggleShuffle(_deviceId);

        // Assert
        wasShuffled.Should().BeTrue();
        session.IsShuffled.Should().BeFalse();
        session.Queue.UpcomingTracks.Should().Equal(_second, _third);
    }

    [Fact]
    public void SkipToNext_Should_ThrowException_When_AnotherDeviceIsActive()
    {
        // Arrange
        PlaybackSession session = CreateSession();

        // Act
        Action act = () => session.SkipToNext(DeviceId.New());

        // Assert
        act.Should().Throw<InvalidDeviceDomainException>();
    }

    [Fact]
    public void Resume_Should_MoveSessionToDevice()
    {
        // Arrange
        PlaybackSession session = CreateSession();
        var otherDeviceId = DeviceId.New();
        session.Pause(_deviceId);

        // Act
        session.Resume(otherDeviceId);

        // Assert
        session.DeviceId.Should().Be(otherDeviceId);
        session.IsPlaying.Should().BeTrue();
    }

    [Fact]
    public void TransferTo_Should_GoOnFromWhereTheSongIsNow()
    {
        // Arrange
        PlaybackSession session = CreateSession();
        var otherDeviceId = DeviceId.New();
        session.SyncPosition(60_000, _deviceId);

        // Act
        session.TransferTo(otherDeviceId, session.UpdatedAtUtc.AddSeconds(4));

        // Assert
        session.DeviceId.Should().Be(otherDeviceId);
        session.IsPlaying.Should().BeTrue();
        session.CurrentPositionMs.Should().Be(64_000);
        session.Queue.UpcomingTracks.Should().Equal(_second, _third);
    }

    [Theory]
    [InlineData(false, 4)]
    [InlineData(true, 3600)]
    public void TransferTo_Should_KeepPosition_When_NothingHasBeenPlaying(bool isPlaying, int secondsLater)
    {
        // Arrange
        PlaybackSession session = CreateSession();
        session.SyncPosition(60_000, _deviceId);
        if (!isPlaying)
        {
            session.Pause(_deviceId);
        }

        // Act
        session.TransferTo(DeviceId.New(), session.UpdatedAtUtc.AddSeconds(secondsLater));

        // Assert
        session.CurrentPositionMs.Should().Be(60_000);
        session.IsPlaying.Should().BeTrue();
    }

    [Fact]
    public void FromSnapshot_Should_RestoreSession()
    {
        // Arrange
        PlaybackSession session = CreateSession();
        session.AddTrackToQueue(TrackId.New());
        session.SkipToNext(_deviceId);
        session.SyncPosition(1500, _deviceId);

        // Act
        var restored = PlaybackSession.FromSnapshot(session.ToSnapshot());

        // Assert
        restored.ToSnapshot().Should().BeEquivalentTo(session.ToSnapshot());
    }

    private PlaybackSession CreateSession(TrackId? startTrackId = null)
        => PlaybackSession.Create(
            PlaybackSessionId.New(), UserId.New(), startTrackId, _deviceId, _context, DateTimeOffset.UtcNow,
            [_first, _second, _third]);
}
