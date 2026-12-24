using SpotifyClone.Catalog.Domain.Aggregates.Lyrics.Exceptions;
using SpotifyClone.Catalog.Domain.Aggregates.Lyrics.ValueObjects;

namespace SpotifyClone.Catalog.Domain.Aggregates.Lyrics.Rules;

public static class LyricsLinesRules
{
    public const short MaxCount = 500;

    public static void Validate(IReadOnlyCollection<LyricsLine> lines)
    {
        ArgumentNullException.ThrowIfNull(lines);

        if (lines.All(l => l.Text.Length == 0))
        {
            throw new InvalidLyricsDomainException("Lyrics must have at least one line with text.");
        }

        if (lines.Count > MaxCount)
        {
            throw new InvalidLyricsDomainException($"Lyrics exceed maximum count of {MaxCount} lines.");
        }

        // Half-synced lyrics couldn't follow the track.
        if (lines.Any(l => l.StartMs is null) && lines.Any(l => l.StartMs is not null))
        {
            throw new InvalidLyricsDomainException("Either every line has a start time, or none has.");
        }

        if (lines.Zip(lines.Skip(1)).Any(pair => pair.Second.StartMs < pair.First.StartMs))
        {
            throw new InvalidLyricsDomainException("Lines must be in the order they are sung.");
        }
    }
}
