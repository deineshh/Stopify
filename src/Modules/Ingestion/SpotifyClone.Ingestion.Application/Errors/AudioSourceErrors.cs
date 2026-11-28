using SpotifyClone.Shared.BuildingBlocks.Application.Errors;

namespace SpotifyClone.Ingestion.Application.Errors;

/// <summary>Why a song's audio could not be downloaded, worded for the uploader. Providers map their own errors to these.</summary>
public static class AudioSourceErrors
{
    public static readonly Error Unavailable = new(
        "AudioSource.Unavailable",
        "The video is unavailable or was removed.");

    public static readonly Error Private = new(
        "AudioSource.Private",
        "The video is private.");

    public static readonly Error AgeRestricted = new(
        "AudioSource.AgeRestricted",
        "The video is age-restricted, so it needs a signed-in account. Set Ingestion:CookiesPath on the server, then retry.");

    public static readonly Error MembersOnly = new(
        "AudioSource.MembersOnly",
        "The video is for channel members only.");

    public static readonly Error Blocked = new(
        "AudioSource.Blocked",
        "The video is not available in the server's country.");

    public static readonly Error BotCheck = new(
        "AudioSource.BotCheck",
        "YouTube asked the server to sign in to prove it isn't a bot. Set Ingestion:CookiesPath on the server, then retry.");

    public static readonly Error TooLarge = new(
        "AudioSource.TooLarge",
        "The audio is larger than the size limit (Ingestion:MaxFileSizeMb).");

    public static readonly Error TimedOut = new(
        "AudioSource.TimedOut",
        "The download took too long. Retry, it usually works the second time.");

    public static readonly Error NoFile = new(
        "AudioSource.NoFile",
        "The downloader finished without producing a file.");

    public static readonly Error NoProvider = new(
        "AudioSource.NoProvider",
        "No downloader is set up for this source.");

    public static readonly Error Failed = new(
        "AudioSource.Failed",
        "The audio could not be downloaded.");

    /// <summary>The downloader's own words, shown under "See details".</summary>
    public static Error Output(string tool, string message)
        => new($"{tool}.Output", message);
}
