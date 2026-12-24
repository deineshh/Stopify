using SpotifyClone.Catalog.Domain.Aggregates.Lyrics.Rules;
using SpotifyClone.Catalog.Domain.Aggregates.Lyrics.ValueObjects;
using SpotifyClone.Shared.BuildingBlocks.Domain.Primitives;
using SpotifyClone.Shared.Kernel.IDs;

namespace SpotifyClone.Catalog.Domain.Aggregates.Lyrics;

/// <summary>
/// The lyrics of a track, with the track's ID. An aggregate of its own, so that loading tracks
/// doesn't load their lyrics.
/// </summary>
public sealed class TrackLyrics : AggregateRoot<TrackId, Guid>
{
    public LyricsLine[] Lines { get; private set; } = [];

    /// <summary>Whether the lyrics can follow the track: either every line has a start time, or none has.</summary>
    public bool IsSynced => Lines.Length > 0 && Lines[0].StartMs is not null;

    public static TrackLyrics Create(TrackId trackId, IReadOnlyCollection<LyricsLine> lines)
    {
        ArgumentNullException.ThrowIfNull(trackId);

        LyricsLinesRules.Validate(lines);

        return new TrackLyrics(trackId, lines);
    }

    public void ReplaceLines(IReadOnlyCollection<LyricsLine> lines)
    {
        LyricsLinesRules.Validate(lines);
        Lines = [.. lines];
    }

    private TrackLyrics(TrackId trackId, IReadOnlyCollection<LyricsLine> lines)
        : base(trackId)
        => Lines = [.. lines];

    private TrackLyrics()
    {
    }
}
