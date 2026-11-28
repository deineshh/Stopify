using System.Text.RegularExpressions;
using SpotifyClone.Catalog.Domain.Aggregates.Albums.Exceptions;

namespace SpotifyClone.Catalog.Domain.Aggregates.Albums.Rules;

public static class AlbumTitleRules
{
    public const short MaxLength = 25;

    public static void Validate(string title)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(title);

        // Any language's letters, numbers, punctuation and symbols (Hungarian "rút", "Beyoncé", "AC/DC");
        // only control characters (line breaks, tabs, invisible formatting) are refused.
        if (!Regex.IsMatch(title, @"^\P{C}*$"))
        {
            throw new InvalidAlbumTitleDomainException("Title contains invalid characters.");
        }

        if (title.Length > MaxLength)
        {
            throw new InvalidAlbumTitleDomainException($"Title exceeds maximum length of {MaxLength} characters.");
        }
    }
}
