using System.Text.RegularExpressions;
using SpotifyClone.Catalog.Domain.Aggregates.Lyrics.Exceptions;
using SpotifyClone.Shared.BuildingBlocks.Domain.Primitives;

namespace SpotifyClone.Catalog.Domain.Aggregates.Lyrics.ValueObjects;

/// <summary>
/// A line of lyrics and, in synced lyrics, when it starts. A line without text is a pause
/// (synced) or the empty line between two verses.
/// </summary>
public sealed record LyricsLine : ValueObject
{
    public const short MaxLength = 300;

    public string Text { get; }
    public int? StartMs { get; }

    public LyricsLine(string text, int? startMs)
    {
        ArgumentNullException.ThrowIfNull(text);

        string normalized = text.Trim();

        if (Regex.IsMatch(normalized, @"\p{Cc}"))
        {
            throw new InvalidLyricsDomainException("A line contains invalid characters.");
        }

        if (normalized.Length > MaxLength)
        {
            throw new InvalidLyricsDomainException($"A line exceeds maximum length of {MaxLength} characters.");
        }

        if (startMs < 0)
        {
            throw new InvalidLyricsDomainException("A line cannot start before the track.");
        }

        Text = normalized;
        StartMs = startMs;
    }
}
