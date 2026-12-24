using FluentAssertions;
using SpotifyClone.Catalog.Domain.Aggregates.Lyrics.Exceptions;
using SpotifyClone.Catalog.Domain.Aggregates.Lyrics.ValueObjects;

namespace SpotifyClone.Catalog.Domain.Tests.Aggregates.Lyrics.ValueObjects;

public sealed class LyricsLineTests
{
    [Fact]
    public void Constructor_Should_TrimText()
    {
        // Act
        var line = new LyricsLine("  A line ", 1500);

        // Assert
        line.Text.Should().Be("A line");
        line.StartMs.Should().Be(1500);
    }

    [Theory]
    [InlineData("Не спи, 世界 ♪ (oh–oh)")]
    [InlineData("👩‍🎤 Où ça ?")]
    [InlineData("")]
    public void Constructor_Should_AcceptAnyLanguageAndEmptyText(string text)
    {
        // Act
        var line = new LyricsLine(text, null);

        // Assert
        line.Text.Should().Be(text);
    }

    [Theory]
    [InlineData("Two\nlines")]
    [InlineData("A\0line")]
    [InlineData("A\tline")]
    public void Constructor_Should_ThrowException_When_TextHasControlCharacters(string text)
    {
        // Act
        Action act = () => _ = new LyricsLine(text, null);

        // Assert
        act.Should().Throw<InvalidLyricsDomainException>();
    }

    [Fact]
    public void Constructor_Should_ThrowException_When_TextIsNull()
    {
        // Act
        Action act = () => _ = new LyricsLine(null!, null);

        // Assert
        act.Should().Throw<ArgumentNullException>();
    }

    [Fact]
    public void Constructor_Should_ThrowException_When_TextIsTooLong()
    {
        // Act
        Action act = () => _ = new LyricsLine(new string('a', LyricsLine.MaxLength + 1), null);

        // Assert
        act.Should().Throw<InvalidLyricsDomainException>();
    }

    [Fact]
    public void Constructor_Should_ThrowException_When_StartIsNegative()
    {
        // Act
        Action act = () => _ = new LyricsLine("A line", -1);

        // Assert
        act.Should().Throw<InvalidLyricsDomainException>();
    }
}
