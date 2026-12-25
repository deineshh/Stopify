namespace SpotifyClone.Catalog.Infrastructure.Providers.LrcLib;

/// <summary>A song as LRCLIB returns it.</summary>
/// <param name="Duration">In seconds.</param>
/// <param name="SyncedLyrics">In LRC format.</param>
internal sealed record LrcLibTrack(
    string? TrackName,
    string? ArtistName,
    double? Duration,
    bool Instrumental,
    string? PlainLyrics,
    string? SyncedLyrics)
{
    public bool IsSynced => !string.IsNullOrWhiteSpace(SyncedLyrics);
}
