using System.Globalization;
using System.Text.RegularExpressions;
using SpotifyClone.Catalog.Domain.Aggregates.Lyrics.Rules;
using SpotifyClone.Catalog.Domain.Aggregates.Lyrics.ValueObjects;

namespace SpotifyClone.Catalog.Infrastructure.Providers.LrcLib;

/// <summary>
/// Turns lyrics files into lines that lyrics can be made of. Nobody is there to correct a file, so
/// lines that make no sense are left out, and the result is empty when it can't be used at all.
/// The web app reads what people paste the same way, but tells them what is wrong.
/// </summary>
internal static partial class LrcParser
{
    /// <summary>LRC: every line starts with its time, like "[01:23.45] The words".</summary>
    public static IReadOnlyList<LyricsLine> ParseSynced(string? lrc)
    {
        var lines = new List<(string Text, int StartMs)>();
        int offsetMs = 0;

        foreach (string line in SplitLines(lrc))
        {
            Match offset = OffsetRegex().Match(line);
            if (offset.Success)
            {
                _ = int.TryParse(offset.Groups["ms"].Value, CultureInfo.InvariantCulture, out offsetMs);
                continue;
            }

            // A chorus can have several times. A line without any is about the file, or was forgotten.
            Match times = LeadingTimesRegex().Match(line);
            if (times.Success)
            {
                string text = WordTimeRegex().Replace(line[times.Length..], " ");
                text = SpacesRegex().Replace(text, " ").Trim();
                lines.AddRange(TimeRegex().Matches(times.Value).Select(time => (text, ToMilliseconds(time))));
            }
        }

        // A positive offset means that the lyrics show up sooner.
        return ToLyricsLines([.. lines
            .Select(l => (l.Text, StartMs: (int?)Math.Max(0, l.StartMs - offsetMs)))
            .OrderBy(l => l.StartMs)]);
    }

    /// <summary>Text with an empty line between two verses, and no more than one.</summary>
    public static IReadOnlyList<LyricsLine> ParsePlain(string? text)
    {
        var lines = new List<(string Text, int? StartMs)>();

        foreach (string line in SplitLines(text))
        {
            if (line.Length > 0 || lines.Count > 0 && lines[^1].Text.Length > 0)
            {
                lines.Add((line, null));
            }
        }

        if (lines.Count > 0 && lines[^1].Text.Length == 0)
        {
            lines.RemoveAt(lines.Count - 1);
        }

        return ToLyricsLines(lines);
    }

    private static IEnumerable<string> SplitLines(string? text)
        => (text ?? string.Empty)
            .ReplaceLineEndings("\n")
            .Split('\n')
            .Select(line => InvalidCharactersRegex().Replace(line.Replace('\t', ' '), string.Empty).Trim());

    private static IReadOnlyList<LyricsLine> ToLyricsLines(List<(string Text, int? StartMs)> lines)
    {
        bool isUsable =
            lines.Any(l => l.Text.Length > 0) &&
            lines.All(l => l.Text.Length <= LyricsLine.MaxLength) &&
            lines.Count <= LyricsLinesRules.MaxCount;

        return isUsable ? [.. lines.Select(l => new LyricsLine(l.Text, l.StartMs))] : [];
    }

    private static int ToMilliseconds(Match time)
    {
        int minutes = int.Parse(time.Groups["minutes"].Value, CultureInfo.InvariantCulture);
        int seconds = int.Parse(time.Groups["seconds"].Value, CultureInfo.InvariantCulture);
        int fraction = int.Parse(time.Groups["fraction"].Value.PadRight(3, '0'), CultureInfo.InvariantCulture);

        return (minutes * 60 + seconds) * 1000 + fraction;
    }

    [GeneratedRegex(@"^\[offset:\s*(?<ms>[+-]?\d{1,6})\s*\]$", RegexOptions.IgnoreCase, matchTimeoutMilliseconds: 1000)]
    private static partial Regex OffsetRegex();

    [GeneratedRegex(@"^(?:\[\d{1,3}:[0-5]?\d(?:[.:]\d{1,3})?\]\s*)+", RegexOptions.None, matchTimeoutMilliseconds: 1000)]
    private static partial Regex LeadingTimesRegex();

    [GeneratedRegex(@"\[(?<minutes>\d{1,3}):(?<seconds>[0-5]?\d)(?:[.:](?<fraction>\d{1,3}))?\]", RegexOptions.None, matchTimeoutMilliseconds: 1000)]
    private static partial Regex TimeRegex();

    /// <summary>Times of single words, "&lt;01:23.45&gt;", in enhanced LRC.</summary>
    [GeneratedRegex(@"<\d{1,3}:[0-5]?\d(?:[.:]\d{1,3})?>", RegexOptions.None, matchTimeoutMilliseconds: 1000)]
    private static partial Regex WordTimeRegex();

    [GeneratedRegex(@" {2,}", RegexOptions.None, matchTimeoutMilliseconds: 1000)]
    private static partial Regex SpacesRegex();

    [GeneratedRegex(@"[\p{Cc}\uFEFF]", RegexOptions.None, matchTimeoutMilliseconds: 1000)]
    private static partial Regex InvalidCharactersRegex();
}
