using System.Globalization;
using System.Text;

namespace SpotifyClone.Ingestion.Application.Services;

internal static class ImportNameNormalizer
{
    /// <summary>Trimmed, single-spaced, lower case: "  DESH " and "desh" are the same name.</summary>
    public static string Normalize(string value)
        => string.Join(' ', value.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            .ToLowerInvariant();

    /// <summary>Letters and digits only, without accents: used to spot close matches.</summary>
    public static string Fold(string value)
    {
        string decomposed = value.Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(decomposed.Length);

        foreach (char c in decomposed)
        {
            if (char.IsLetterOrDigit(c) &&
                CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
            {
                builder.Append(char.ToLowerInvariant(c));
            }
        }

        return builder.ToString();
    }

    /// <summary>Escapes ILIKE wildcards so a name like "100%" is searched literally.</summary>
    public static string EscapeLikePattern(string value)
        => value
            .Replace(@"\", @"\\", StringComparison.Ordinal)
            .Replace("%", @"\%", StringComparison.Ordinal)
            .Replace("_", @"\_", StringComparison.Ordinal);
}
