namespace SpotifyClone.Catalog.Infrastructure.Configuration;

public sealed record LyricsOptions
{
    public const string SectionName = "Lyrics";

    /// <summary>
    /// Whether released songs without lyrics are looked up by themselves. That sends their title,
    /// artists, album and length to LRCLIB. People can look them up in the editor either way.
    /// </summary>
    public bool AutomaticSearch { get; init; } = true;

    public string LrcLibUrl { get; init; } = "https://lrclib.net";

    /// <summary>How long looking up a song may take in all. The web app gives up on a request after 15 seconds.</summary>
    public int TimeoutSeconds { get; init; } = 12;
}
