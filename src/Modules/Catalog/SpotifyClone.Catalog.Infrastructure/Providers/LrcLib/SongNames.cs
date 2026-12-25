using System.Text;
using System.Text.RegularExpressions;

namespace SpotifyClone.Catalog.Infrastructure.Providers.LrcLib;

/// <summary>Titles and artists as different people write them.</summary>
internal static partial class SongNames
{
    private const string Notes =
        @"official|remaster(?:ed)?|lyrics?|visuali[sz]er|audio|video|explicit|clean|mono|stereo|hd|hq|4k|" +
        @"album\s+version|single\s+version|radio\s+edit|original\s+mix|bonus\s+track";

    private const string Guests = @"feat\.?|ft\.?|featuring";

    /// <summary>
    /// Leaves out what isn't part of the title itself: guests, "Official Video", "2011 Remaster".
    /// "Live", "Remix" and the like stay, because those are other recordings.
    /// </summary>
    public static string CleanTitle(string title)
    {
        string clean = NoteInBracketsRegex().Replace(title, string.Empty);
        clean = NoteAfterDashRegex().Replace(clean, string.Empty);
        clean = GuestsRegex().Replace(clean, string.Empty).Trim();

        return clean.Length > 0 ? clean : title.Trim();
    }

    /// <summary>"Someone, Another &amp; A Third feat. A Fourth" as four names.</summary>
    public static IEnumerable<string> SplitArtists(string artists)
        => ArtistSeparatorRegex().Split(artists).Where(a => a.Length > 0);

    /// <summary>Regardless of case, accents, spaces and punctuation.</summary>
    public static bool AreSame(string first, string second)
    {
        string foldedFirst = Fold(first);
        string foldedSecond = Fold(second);

        // Of a name like "!!!" nothing is left to compare.
        return foldedFirst.Length > 0 || foldedSecond.Length > 0
            ? foldedFirst == foldedSecond
            : string.Equals(first.Trim(), second.Trim(), StringComparison.OrdinalIgnoreCase);
    }

    private static string Fold(string name)
    {
        // Accents become characters of their own, which aren't letters.
        IEnumerable<char> letters = name
            .Replace("&", " and ", StringComparison.Ordinal)
            .Normalize(NormalizationForm.FormKD)
            .Where(char.IsLetterOrDigit)
            .Select(char.ToLowerInvariant);

        return string.Concat(letters);
    }

    [GeneratedRegex(@"\s*[\(\[](?:(?:" + Guests + @"|with|prod\.?|from)\s[^\)\]]*|[^\)\]]*\b(?:" + Notes + @")\b[^\)\]]*)[\)\]]", RegexOptions.IgnoreCase, matchTimeoutMilliseconds: 1000)]
    private static partial Regex NoteInBracketsRegex();

    [GeneratedRegex(@"\s+[-–—]\s+[^-–—]*\b(?:" + Notes + @")\b[^-–—]*$", RegexOptions.IgnoreCase, matchTimeoutMilliseconds: 1000)]
    private static partial Regex NoteAfterDashRegex();

    [GeneratedRegex(@"\s+(?:[-–—]\s+)?(?:" + Guests + @")\s+.+$", RegexOptions.IgnoreCase, matchTimeoutMilliseconds: 1000)]
    private static partial Regex GuestsRegex();

    [GeneratedRegex(@"\s*[,;/+]\s*|\s+(?:&|x|×|and|with|vs\.?|" + Guests + @")\s+", RegexOptions.IgnoreCase, matchTimeoutMilliseconds: 1000)]
    private static partial Regex ArtistSeparatorRegex();
}
