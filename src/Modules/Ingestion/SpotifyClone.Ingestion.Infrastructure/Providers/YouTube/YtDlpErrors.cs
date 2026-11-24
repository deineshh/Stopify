using SpotifyClone.Ingestion.Application.Errors;
using SpotifyClone.Shared.BuildingBlocks.Application.Errors;

namespace SpotifyClone.Ingestion.Infrastructure.Providers.YouTube;

/// <summary>
/// Turns what yt-dlp printed on failure into <see cref="AudioSourceErrors"/>: the first error is the
/// reason in the uploader's words, the second yt-dlp's own "ERROR:" line for "See details".
/// </summary>
internal static class YtDlpErrors
{
    private const string Tool = "YtDlp";

    // Matched case-insensitively against yt-dlp's message; the first match wins.
    private static readonly (string Text, Error Error)[] _known =
    [
        ("Sign in to confirm you", AudioSourceErrors.BotCheck),
        ("confirm your age", AudioSourceErrors.AgeRestricted),
        ("age-restricted", AudioSourceErrors.AgeRestricted),
        ("Private video", AudioSourceErrors.Private),
        ("members-only", AudioSourceErrors.MembersOnly),
        ("Join this channel", AudioSourceErrors.MembersOnly),
        ("not available in your country", AudioSourceErrors.Blocked),
        ("blocked it in your country", AudioSourceErrors.Blocked),
        ("larger than max-filesize", AudioSourceErrors.TooLarge),
        ("File is larger than", AudioSourceErrors.TooLarge),
        ("Video unavailable", AudioSourceErrors.Unavailable),
        ("has been removed", AudioSourceErrors.Unavailable),
        ("This video is not available", AudioSourceErrors.Unavailable),
        ("timed out", AudioSourceErrors.TimedOut),
    ];

    public static Error[] FromOutput(string standardError)
    {
        string message = ErrorLine(standardError);
        Error reason = _known
            .FirstOrDefault(known => message.Contains(known.Text, StringComparison.OrdinalIgnoreCase))
            .Error ?? AudioSourceErrors.Failed;

        return string.IsNullOrWhiteSpace(message)
            ? [reason]
            : [reason, AudioSourceErrors.Output(Tool, message)];
    }

    /// <summary>yt-dlp's last "ERROR:" line without its prefix, or the last line it printed.</summary>
    private static string ErrorLine(string standardError)
    {
        string[] lines = standardError.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        string? error = lines.LastOrDefault(line => line.StartsWith("ERROR:", StringComparison.Ordinal));

        return (error ?? lines.LastOrDefault() ?? string.Empty)
            .Replace("ERROR:", string.Empty, StringComparison.Ordinal)
            .Trim();
    }
}
