using SpotifyClone.Catalog.Application.Abstractions.Providers.Models;

namespace SpotifyClone.Catalog.Infrastructure.Providers.LrcLib;

/// <summary>
/// Picks the song that was meant out of search results. Wrong lyrics are worse than none, so the
/// title and an artist have to be the same, and the length has to be close.
/// </summary>
internal static class LrcLibMatcher
{
    /// <summary>LRCLIB itself allows 2 seconds; one more for how lengths are rounded.</summary>
    private const double MaxSameRecordingSeconds = 3;

    /// <summary>A video with an intro, or a radio edit. Further apart it can be another song of the same name.</summary>
    private const double MaxSameSongSeconds = 45;

    /// <summary>The results that are this song, the best one first.</summary>
    public static IEnumerable<LrcLibTrack> Rank(SongToFind song, IEnumerable<LrcLibTrack> tracks)
        => tracks
            .Where(t => IsSameSong(song, t))
            .OrderByDescending(t => IsSameRecording(song, t))
            .ThenBy(t => t.Instrumental)
            .ThenByDescending(t => t.IsSynced)
            .ThenBy(t => SecondsApart(song, t));

    public static bool IsSameRecording(SongToFind song, LrcLibTrack track)
        => SecondsApart(song, track) <= MaxSameRecordingSeconds;

    private static bool IsSameSong(SongToFind song, LrcLibTrack track)
        => SongNames.AreSame(SongNames.CleanTitle(song.Title), SongNames.CleanTitle(track.TrackName ?? string.Empty)) &&
            HasOneOf(song.Artists, track.ArtistName ?? string.Empty) &&
            SecondsApart(song, track) <= (track.Instrumental ? MaxSameRecordingSeconds : MaxSameSongSeconds);

    private static bool HasOneOf(IReadOnlyList<string> artists, string artistNames)
        => SongNames.SplitArtists(artistNames)
            .Prepend(artistNames)
            .Any(name => artists.Any(artist => SongNames.AreSame(artist, name)));

    private static double SecondsApart(SongToFind song, LrcLibTrack track)
        => Math.Abs((song.Duration?.TotalSeconds - track.Duration) ?? double.PositiveInfinity);
}
