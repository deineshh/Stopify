using System.Text.RegularExpressions;
using SpotifyClone.Catalog.Domain.Aggregates.Tracks.Exceptions;

namespace SpotifyClone.Catalog.Domain.Aggregates.Tracks.Rules;

public static class TrackTitleRules
{
    public const short MaxLength = 128;

    public static void Validate(string title)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(title);

        // Any language's letters, numbers, punctuation and symbols (Hungarian "rút", "Beyoncé", "AC/DC");
        // only control characters (line breaks, tabs, invisible formatting) are refused.
        if (!Regex.IsMatch(title, @"^\P{C}*$"))
        {
            throw new InvalidTrackTitleDomainException("Title contains invalid characters.");
        }

        if (title.Length > MaxLength)
        {
            throw new InvalidTrackTitleDomainException($"Title exceeds maximum length of {MaxLength} characters.");
        }
    }
}
