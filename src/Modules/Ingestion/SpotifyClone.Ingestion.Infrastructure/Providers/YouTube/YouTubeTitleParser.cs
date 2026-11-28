using System.Globalization;
using System.Text.RegularExpressions;
using SpotifyClone.Ingestion.Application.Abstractions.Providers.Models;

namespace SpotifyClone.Ingestion.Infrastructure.Providers.YouTube;

/// <summary>
/// Turns a YouTube video into a song: YouTube Music "Topic" uploads carry real track, artist and album
/// fields; ordinary music videos are parsed from titles like "Artist - Song (Official Video)".
/// </summary>
internal static partial class YouTubeTitleParser
{
    private const string TopicSuffix = " - Topic";

    public static SourceTrackMetadata Parse(YtDlpInfo info, string externalId)
    {
        (string title, List<string> mainArtists) = string.IsNullOrWhiteSpace(info.Track)
            ? ParseVideoTitle(info)
            : (info.Track.Trim(), TopicArtists(info));

        (string cleanTitle, List<string> featuredFromTitle) = ExtractFeatured(title);
        List<string> featured = [.. featuredFromTitle
            .Concat(mainArtists.SelectMany(a => ExtractFeatured(a).Featured))
            .Distinct(StringComparer.OrdinalIgnoreCase)];
        List<string> main = [.. mainArtists
            .Select(a => ExtractFeatured(a).Text)
            .Where(a => a.Length > 0)
            .Distinct(StringComparer.OrdinalIgnoreCase)];

        return new SourceTrackMetadata(
            externalId,
            info.WebpageUrl ?? YouTubeUrls.Watch(externalId),
            cleanTitle.Length > 0 ? cleanTitle : title,
            main,
            [.. featured.Where(f => !main.Contains(f, StringComparer.OrdinalIgnoreCase))],
            string.IsNullOrWhiteSpace(info.Album) ? null : info.Album.Trim(),
            ReleaseDate(info),
            info.Duration is double seconds ? TimeSpan.FromSeconds(seconds) : null,
            BestThumbnail(info));
    }

    public static string StripTopic(string channel)
        => channel.EndsWith(TopicSuffix, StringComparison.OrdinalIgnoreCase)
            ? channel[..^TopicSuffix.Length].Trim()
            : channel.Trim();

    private static (string Title, List<string> Artists) ParseVideoTitle(YtDlpInfo info)
    {
        string cleaned = Clean(info.Title ?? string.Empty);
        string channelArtist = StripTopic(info.Channel ?? info.Uploader ?? string.Empty);

        Match match = ArtistTitleRegex().Match(cleaned);
        if (!match.Success)
        {
            return (cleaned, channelArtist.Length > 0 ? [channelArtist] : []);
        }

        return (match.Groups["title"].Value.Trim(), SplitArtists(match.Groups["artists"].Value));
    }

    private static List<string> TopicArtists(YtDlpInfo info)
    {
        if (info.Artists is { Count: > 0 })
        {
            return [.. info.Artists.Select(a => a.Trim())];
        }

        return string.IsNullOrWhiteSpace(info.Artist)
            ? [StripTopic(info.Channel ?? info.Uploader ?? string.Empty)]
            : SplitArtists(info.Artist);
    }

    private static List<string> SplitArtists(string artists)
        => [.. ArtistSeparatorRegex()
            .Split(artists)
            .Select(a => a.Trim())
            .Where(a => a.Length > 0)];

    private static (string Text, List<string> Featured) ExtractFeatured(string text)
    {
        Match match = FeaturingRegex().Match(text);
        if (!match.Success)
        {
            return (text.Trim(), []);
        }

        string remaining = text.Remove(match.Index, match.Length).Trim();
        return (remaining, SplitArtists(match.Groups["featured"].Value));
    }

    private static string Clean(string title)
    {
        string withoutNoise = NoiseRegex().Replace(title, string.Empty);
        return WhitespaceRegex().Replace(withoutNoise, " ").Trim();
    }

    private static DateOnly? ReleaseDate(YtDlpInfo info)
    {
        if (TryParseDate(info.ReleaseDate, out DateOnly releaseDate))
        {
            return releaseDate;
        }

        if (info.ReleaseYear is int year && year > 0)
        {
            return new DateOnly(year, 1, 1);
        }

        return TryParseDate(info.UploadDate, out DateOnly uploadDate) ? uploadDate : null;
    }

    private static bool TryParseDate(string? value, out DateOnly date)
        => DateOnly.TryParseExact(value, "yyyyMMdd", CultureInfo.InvariantCulture, DateTimeStyles.None, out date);

    private static string? BestThumbnail(YtDlpInfo info)
        => info.Thumbnails?
            .Where(t => !string.IsNullOrWhiteSpace(t.Url) && t.Width is not null && t.Height is not null)
            .OrderByDescending(t => t.Width!.Value * t.Height!.Value)
            .Select(t => t.Url)
            .FirstOrDefault()
            ?? info.Thumbnail;

    [GeneratedRegex(@"^(?<artists>.+?)\s+[-–—]\s+(?<title>.+)$", RegexOptions.None, matchTimeoutMilliseconds: 1000)]
    private static partial Regex ArtistTitleRegex();

    [GeneratedRegex(@"\s*,\s*|\s+&\s+|\s+[xX×]\s+", RegexOptions.None, matchTimeoutMilliseconds: 1000)]
    private static partial Regex ArtistSeparatorRegex();

    [GeneratedRegex(@"[\(\[]?\s*\b(?:feat\.?|ft\.?|featuring)\s+(?<featured>[^\)\]]+?)\s*[\)\]]?\s*$", RegexOptions.IgnoreCase, matchTimeoutMilliseconds: 1000)]
    private static partial Regex FeaturingRegex();

    [GeneratedRegex(@"[\(\[](?:official\s*)?(?:music\s*)?(?:video|audio|lyrics?|lyric\s*video|visuali[sz]er|clip|hd|4k|hq)[^\)\]]*[\)\]]|\b(?:official\s+(?:music\s+)?video|lyric\s+video)\b", RegexOptions.IgnoreCase, matchTimeoutMilliseconds: 1000)]
    private static partial Regex NoiseRegex();

    [GeneratedRegex(@"\s{2,}", RegexOptions.None, matchTimeoutMilliseconds: 1000)]
    private static partial Regex WhitespaceRegex();
}
