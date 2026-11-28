namespace SpotifyClone.Ingestion.Infrastructure.Providers.YouTube;

internal static class YouTubeUrls
{
    private static readonly string[] _hosts =
    [
        "youtube.com",
        "www.youtube.com",
        "m.youtube.com",
        "music.youtube.com",
        "youtu.be",
    ];

    public static bool IsYouTube(Uri url)
        => (url.Scheme == Uri.UriSchemeHttps || url.Scheme == Uri.UriSchemeHttp) &&
            _hosts.Contains(url.Host, StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Only a /playlist link imports a whole playlist. A watch link that also carries &amp;list=
    /// (a video opened from a playlist) imports just that video.
    /// </summary>
    public static bool IsPlaylist(Uri url)
        => url.AbsolutePath.Equals("/playlist", StringComparison.OrdinalIgnoreCase);

    public static string Watch(string videoId)
        => $"https://www.youtube.com/watch?v={Uri.EscapeDataString(videoId)}";
}
