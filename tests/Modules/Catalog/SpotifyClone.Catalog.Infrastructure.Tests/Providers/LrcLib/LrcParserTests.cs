using FluentAssertions;
using SpotifyClone.Catalog.Domain.Aggregates.Lyrics.Rules;
using SpotifyClone.Catalog.Domain.Aggregates.Lyrics.ValueObjects;
using SpotifyClone.Catalog.Infrastructure.Providers.LrcLib;

namespace SpotifyClone.Catalog.Infrastructure.Tests.Providers.LrcLib;

public sealed class LrcParserTests
{
    [Fact]
    public void ParseSynced_Should_ReadTimes()
    {
        // Act
        IReadOnlyList<LyricsLine> lines = LrcParser.ParseSynced(
            "[00:01.5] Tenths\n[00:12.34] Hundredths\r\n[01:02.345] Thousandths\r[02:03]No fraction\n[100:00:10] Colon");

        // Assert
        lines.Should().Equal(
            new LyricsLine("Tenths", 1500),
            new LyricsLine("Hundredths", 12340),
            new LyricsLine("Thousandths", 62345),
            new LyricsLine("No fraction", 123000),
            new LyricsLine("Colon", 6000100));
    }

    [Fact]
    public void ParseSynced_Should_KeepPauses_And_RepeatChorus()
    {
        // Act
        IReadOnlyList<LyricsLine> lines = LrcParser.ParseSynced("""
            [00:10.00][00:30.00] Chorus
            [00:20.00]
            [00:25.00] Verse
            """);

        // Assert
        lines.Should().Equal(
            new LyricsLine("Chorus", 10000),
            new LyricsLine("", 20000),
            new LyricsLine("Verse", 25000),
            new LyricsLine("Chorus", 30000));
    }

    [Fact]
    public void ParseSynced_Should_LeaveOutHeadersLinesWithoutTimeAndWordTimes()
    {
        // Act
        IReadOnlyList<LyricsLine> lines = LrcParser.ParseSynced("""
            [ar:Someone]
            Lyrics by nobody
            [00:01.00] <00:01.00> Word <00:01.50> by <00:02.00> word
            """);

        // Assert
        lines.Should().Equal(new LyricsLine("Word by word", 1000));
    }

    [Theory]
    [InlineData("+500", 500)]
    [InlineData("-500", 1500)]
    [InlineData("2000", 0)]
    public void ParseSynced_Should_ApplyOffset(string offset, int expectedStartMs)
    {
        // Act
        IReadOnlyList<LyricsLine> lines = LrcParser.ParseSynced($"[offset:{offset}]\n[00:01.00] A line");

        // Assert
        lines.Should().Equal(new LyricsLine("A line", expectedStartMs));
    }

    [Fact]
    public void ParsePlain_Should_KeepOneEmptyLineBetweenVerses()
    {
        // Act
        IReadOnlyList<LyricsLine> lines = LrcParser.ParsePlain("\n\nFirst\tverse \n\n\n\u0007Second verse\n\n");

        // Assert
        lines.Should().Equal(
            new LyricsLine("First verse", null),
            new LyricsLine("", null),
            new LyricsLine("Second verse", null));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  \n ")]
    public void Parse_Should_ReturnNothing_When_ThereIsNoText(string? text)
    {
        // Assert
        LrcParser.ParseSynced(text).Should().BeEmpty();
        LrcParser.ParsePlain(text).Should().BeEmpty();
    }

    [Fact]
    public void Parse_Should_ReturnNothing_When_LyricsBreakTheRules()
    {
        // Arrange
        string longLine = new('a', LyricsLine.MaxLength + 1);
        string manyLines = string.Join('\n', Enumerable.Repeat("[00:01.00] A line", LyricsLinesRules.MaxCount + 1));

        // Assert
        LrcParser.ParseSynced("[00:01.00]\n[00:02.00]").Should().BeEmpty();
        LrcParser.ParseSynced($"[00:01.00] {longLine}").Should().BeEmpty();
        LrcParser.ParseSynced(manyLines).Should().BeEmpty();
        LrcParser.ParsePlain(longLine).Should().BeEmpty();
    }
}
