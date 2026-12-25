using FluentAssertions;
using SpotifyClone.Catalog.Infrastructure.Providers.LrcLib;

namespace SpotifyClone.Catalog.Infrastructure.Tests.Providers.LrcLib;

public sealed class SongNamesTests
{
    [Theory]
    [InlineData("Paper Moon", "Paper Moon")]
    [InlineData("Paper Moon (feat. Someone)", "Paper Moon")]
    [InlineData("Paper Moon [ft. Someone & Another]", "Paper Moon")]
    [InlineData("Paper Moon feat. Someone", "Paper Moon")]
    [InlineData("Paper Moon - feat. Someone", "Paper Moon")]
    [InlineData("Paper Moon (with Someone)", "Paper Moon")]
    [InlineData("Paper Moon (Official Music Video)", "Paper Moon")]
    [InlineData("Paper Moon (2011 Remaster) [Lyrics]", "Paper Moon")]
    [InlineData("Paper Moon - 2011 Remaster", "Paper Moon")]
    [InlineData("Paper Moon - Remastered 2011", "Paper Moon")]
    [InlineData("Paper Moon - Radio Edit", "Paper Moon")]
    [InlineData("(Official Video)", "(Official Video)")]
    public void CleanTitle_Should_LeaveOutNotes(string title, string expected)
        => SongNames.CleanTitle(title).Should().Be(expected);

    [Theory]
    [InlineData("Paper Moon (Live)")]
    [InlineData("Paper Moon (Someone Remix)")]
    [InlineData("Paper Moon - Acoustic")]
    [InlineData("Paper Moon (Instrumental)")]
    [InlineData("Paper Moon, Pt. 2")]
    [InlineData("(Not) Without a Paper Moon")]
    [InlineData("The Lyrics of a Paper Moon")]
    [InlineData("Left - Right")]
    public void CleanTitle_Should_KeepWhatMakesItAnotherSong(string title)
        => SongNames.CleanTitle(title).Should().Be(title);

    [Theory]
    [InlineData("Some One", "some one")]
    [InlineData("Beyoncé", "BEYONCE")]
    [InlineData("Rock & Roll", "rock and roll")]
    [InlineData("Don't Stop", "Dont Stop")]
    [InlineData("Океан Ельзи", "океан ельзи")]
    [InlineData("!!!", "!!!")]
    public void AreSame_Should_IgnoreHowNamesAreWritten(string first, string second)
        => SongNames.AreSame(first, second).Should().BeTrue();

    [Theory]
    [InlineData("Some One", "Some Two")]
    [InlineData("!!!", "???")]
    [InlineData("!!!", "A")]
    public void AreSame_Should_TellNamesApart(string first, string second)
        => SongNames.AreSame(first, second).Should().BeFalse();

    [Fact]
    public void SplitArtists_Should_FindEveryName()
        => SongNames.SplitArtists("First, Second & Third feat. Fourth x Fifth").Should().Equal(
            "First", "Second", "Third", "Fourth", "Fifth");
}
