using FluentAssertions;
using SpotifyClone.Catalog.Application.Abstractions.Providers.Models;
using SpotifyClone.Catalog.Infrastructure.Providers.LrcLib;

namespace SpotifyClone.Catalog.Infrastructure.Tests.Providers.LrcLib;

public sealed class LrcLibMatcherTests
{
    private static readonly SongToFind _song = new(
        "Paper Moon", ["Someone", "Another"], "Album", TimeSpan.FromSeconds(180.4));

    [Fact]
    public void Rank_Should_PreferSameRecording_ThenSyncedLyrics_ThenClosestLength()
    {
        // Arrange
        LrcLibTrack longer = Track(200);
        LrcLibTrack plain = Track(180, synced: false);
        LrcLibTrack close = Track(182);
        LrcLibTrack closest = Track(180);
        LrcLibTrack instrumental = Track(180) with { Instrumental = true };

        // Act
        IEnumerable<LrcLibTrack> ranked = LrcLibMatcher.Rank(
            _song, [longer, instrumental, plain, close, closest]);

        // Assert
        ranked.Should().Equal(closest, close, plain, instrumental, longer);
    }

    [Theory]
    [InlineData("PAPER MOON (feat. Guest)", "Someone")]
    [InlineData("Paper Moon - Remastered", "Another feat. Someone")]
    [InlineData("Paper Moon", "Nobody, Someone")]
    public void Rank_Should_RecogniseTheSong_HoweverItIsWritten(string title, string artist)
        => LrcLibMatcher.Rank(_song, [Track(180, title, artist)]).Should().ContainSingle();

    [Theory]
    [InlineData("Paper Moon", "Nobody", 180)]
    [InlineData("Paper Moons", "Someone", 180)]
    [InlineData("Paper Moon (Live)", "Someone", 180)]
    [InlineData("Paper Moon", "Someone Else", 180)]
    [InlineData("Paper Moon", "Someone", 240)]
    public void Rank_Should_LeaveOutOtherSongs(string title, string artist, double duration)
        => LrcLibMatcher.Rank(_song, [Track(duration, title, artist)]).Should().BeEmpty();

    [Fact]
    public void Rank_Should_LeaveOutTracksWithoutNamesOrLength()
        => LrcLibMatcher
            .Rank(_song, [Track(180) with { Duration = null }, Track(180) with { TrackName = null, ArtistName = null }])
            .Should().BeEmpty();

    [Theory]
    [InlineData(183, true)]
    [InlineData(184, false)]
    [InlineData(177.4, true)]
    public void IsSameRecording_Should_CompareLengths(double duration, bool expected)
        => LrcLibMatcher.IsSameRecording(_song, Track(duration)).Should().Be(expected);

    private static LrcLibTrack Track(
        double duration,
        string title = "Paper Moon",
        string artist = "Someone",
        bool synced = true)
        => new(title, artist, duration, false, "A line", synced ? "[00:01.00] A line" : null);
}
