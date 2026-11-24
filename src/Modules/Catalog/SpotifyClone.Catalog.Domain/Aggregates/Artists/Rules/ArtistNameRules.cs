using System.Text.RegularExpressions;
using SpotifyClone.Catalog.Domain.Aggregates.Artists.Exceptions;

namespace SpotifyClone.Catalog.Domain.Aggregates.Artists.Rules;

public static class ArtistNameRules
{
    public const short MaxLength = 30;

    public static void Validate(string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        // Any language's letters, numbers, punctuation and symbols (Hungarian "rút", "Beyoncé", "AC/DC");
        // only control characters (line breaks, tabs, invisible formatting) are refused.
        if (!Regex.IsMatch(name, @"^\P{C}*$"))
        {
            throw new InvalidArtistNameDomainException("Name contains invalid characters.");
        }

        if (name.Length > MaxLength)
        {
            throw new InvalidArtistNameDomainException($"Name exceeds maximum length of {MaxLength} characters.");
        }
    }
}
