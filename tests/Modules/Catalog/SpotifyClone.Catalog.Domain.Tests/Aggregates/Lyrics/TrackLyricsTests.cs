using FluentAssertions;
using SpotifyClone.Catalog.Domain.Aggregates.Lyrics;
using SpotifyClone.Catalog.Domain.Aggregates.Lyrics.Exceptions;
using SpotifyClone.Catalog.Domain.Aggregates.Lyrics.Rules;
using SpotifyClone.Catalog.Domain.Aggregates.Lyrics.ValueObjects;
using SpotifyClone.Shared.Kernel.IDs;

namespace SpotifyClone.Catalog.Domain.Tests.Aggregates.Lyrics;

public sealed class TrackLyricsTests
{
    private readonly TrackId _trackId = TrackId.New();

    [Fact]
    public void Create_Should_CreatePlainLyrics_When_NoLineHasStartTime()
    {
        // Arrange
        LyricsLine[] lines = [new("First line", null), new("", null), new("Second line", null)];

        // Act
        var lyrics = TrackLyrics.Create(_trackId, lines);

        // Assert
        lyrics.Id.Should().Be(_trackId);
        lyrics.Lines.Should().Equal(lines);
        lyrics.IsSynced.Should().BeFalse();
        lyrics.Provider.Should().BeNull();
    }

    [Fact]
    public void Create_Should_CreateSyncedLyrics_When_EveryLineHasStartTime()
    {
        // Act
        var lyrics = TrackLyrics.Create(
            _trackId, [new("", 0), new("First line", 1200), new("Sung at once", 1200)]);

        // Assert
        lyrics.IsSynced.Should().BeTrue();
    }

    [Fact]
    public void Create_Should_ThrowException_When_TrackIdIsNull()
    {
        // Act
        Action act = () => TrackLyrics.Create(null!, [new("First line", null)]);

        // Assert
        act.Should().Throw<ArgumentNullException>();
    }

    [Fact]
    public void Create_Should_ThrowException_When_LinesAreEmpty()
    {
        // Act
        Action act = () => TrackLyrics.Create(_trackId, []);

        // Assert
        act.Should().Throw<InvalidLyricsDomainException>();
    }

    [Fact]
    public void Create_Should_ThrowException_When_NoLineHasText()
    {
        // Act
        Action act = () => TrackLyrics.Create(_trackId, [new("", 0), new("  ", 1000)]);

        // Assert
        act.Should().Throw<InvalidLyricsDomainException>();
    }

    [Fact]
    public void Create_Should_ThrowException_When_OnlySomeLinesHaveStartTime()
    {
        // Act
        Action act = () => TrackLyrics.Create(_trackId, [new("First line", 0), new("Second line", null)]);

        // Assert
        act.Should().Throw<InvalidLyricsDomainException>();
    }

    [Fact]
    public void Create_Should_ThrowException_When_LinesAreNotInOrder()
    {
        // Act
        Action act = () => TrackLyrics.Create(_trackId, [new("First line", 2000), new("Second line", 1000)]);

        // Assert
        act.Should().Throw<InvalidLyricsDomainException>();
    }

    [Theory]
    [InlineData(LyricsLinesRules.MaxCount, false)]
    [InlineData(LyricsLinesRules.MaxCount + 1, true)]
    public void Create_Should_LimitNumberOfLines(int count, bool shouldThrow)
    {
        // Arrange
        LyricsLine[] lines = [.. Enumerable.Range(1, count).Select(i => new LyricsLine($"Line {i}", null))];

        // Act
        Action act = () => TrackLyrics.Create(_trackId, lines);

        // Assert
        if (shouldThrow)
        {
            act.Should().Throw<InvalidLyricsDomainException>();
        }
        else
        {
            act.Should().NotThrow();
        }
    }

    [Fact]
    public void ReplaceLines_Should_ReplaceLines()
    {
        // Arrange
        var lyrics = TrackLyrics.Create(_trackId, [new("First line", null)]);

        // Act
        lyrics.ReplaceLines([new("Another line", 500)]);

        // Assert
        lyrics.Lines.Should().Equal(new LyricsLine("Another line", 500));
        lyrics.IsSynced.Should().BeTrue();
    }

    [Fact]
    public void ReplaceLines_Should_MakeThemAPersonsLyrics()
    {
        // Arrange
        var lyrics = TrackLyrics.Create(_trackId, [new("First line", null)], "Provider");

        // Act
        lyrics.ReplaceLines([new("Another line", null)]);

        // Assert
        lyrics.Provider.Should().BeNull();
    }

    [Fact]
    public void ReplaceLines_Should_ThrowException_And_KeepLines_When_LinesAreInvalid()
    {
        // Arrange
        var lyrics = TrackLyrics.Create(_trackId, [new("First line", null)], "Provider");

        // Act
        Action act = () => lyrics.ReplaceLines([]);

        // Assert
        act.Should().Throw<InvalidLyricsDomainException>();
        lyrics.Lines.Should().Equal(new LyricsLine("First line", null));
        lyrics.Provider.Should().Be("Provider");
    }
}
