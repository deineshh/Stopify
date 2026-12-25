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
    public const short MaxProviderLength = 50;

    public LyricsLine[] Lines { get; private set; } = [];

    /// <summary>Where the lyrics were found by themselves; <see langword="null"/> when a person wrote them.</summary>
    public string? Provider { get; private set; }

    /// <summary>Whether the lyrics can follow the track: either every line has a start time, or none has.</summary>
    public bool IsSynced => Lines.Length > 0 && Lines[0].StartMs is not null;

    public static TrackLyrics Create(
        TrackId trackId,
        IReadOnlyCollection<LyricsLine> lines,
        string? provider = null)
    {
        ArgumentNullException.ThrowIfNull(trackId);

        LyricsLinesRules.Validate(lines);

        return new TrackLyrics(trackId, lines, provider);
    }

    /// <summary>Makes them a person's lyrics, wherever the earlier ones were from.</summary>
    public void ReplaceLines(IReadOnlyCollection<LyricsLine> lines)
    {
        LyricsLinesRules.Validate(lines);
        Lines = [.. lines];
        Provider = null;
    }

    private TrackLyrics(
        TrackId trackId,
        IReadOnlyCollection<LyricsLine> lines,
        string? provider)
        : base(trackId)
    {
        Lines = [.. lines];
        Provider = provider;
    }

    private TrackLyrics()
    {
    }
}
