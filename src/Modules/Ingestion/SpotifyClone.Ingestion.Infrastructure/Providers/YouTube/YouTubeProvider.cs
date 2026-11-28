using System.Globalization;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SpotifyClone.Ingestion.Application.Abstractions.Providers;
using SpotifyClone.Ingestion.Application.Abstractions.Providers.Models;
using SpotifyClone.Ingestion.Application.Errors;
using SpotifyClone.Ingestion.Domain.Aggregates.ImportBatches.ValueObjects;
using SpotifyClone.Ingestion.Infrastructure.Configuration;
using SpotifyClone.Ingestion.Infrastructure.Processes;
using SpotifyClone.Shared.BuildingBlocks.Application.Results;

namespace SpotifyClone.Ingestion.Infrastructure.Providers.YouTube;

/// <summary>
/// YouTube through yt-dlp. Every call starts yt-dlp with a fixed argument list (no shell),
/// so a pasted link can never become part of a command.
/// </summary>
internal sealed class YouTubeProvider(
    IProcessRunner processRunner,
    IOptions<IngestionOptions> options,
    ILogger<YouTubeProvider> logger)
    : IMetadataProvider, IAudioSourceProvider
{
    private static readonly JsonSerializerOptions _jsonOptions = new() { PropertyNameCaseInsensitive = true };

    private readonly IProcessRunner _processRunner = processRunner;
    private readonly IngestionOptions _options = options.Value;
    private readonly ILogger<YouTubeProvider> _logger = logger;

    public string Provider => ImportSource.YouTube;

    public bool CanHandle(Uri url)
        => YouTubeUrls.IsYouTube(url);

    public async Task<SourceListing> ListAsync(
        Uri url,
        CancellationToken cancellationToken = default)
    {
        if (!YouTubeUrls.IsPlaylist(url))
        {
            YtDlpInfo video = await DumpAsync(url.AbsoluteUri, flatPlaylist: false, cancellationToken);
            return new SourceListing(null, [ToEntry(video, null)]);
        }

        YtDlpInfo playlist = await DumpAsync(url.AbsoluteUri, flatPlaylist: true, cancellationToken);
        string? playlistTitle = CleanPlaylistTitle(playlist.Title);

        return new SourceListing(
            playlistTitle,
            [.. (playlist.Entries ?? [])
                .Where(e => !string.IsNullOrWhiteSpace(e.Id))
                .Select(e => ToEntry(e, playlistTitle))]);
    }

    public async Task<SourceTrackMetadata> ReadTrackAsync(
        SourceListingEntry entry,
        CancellationToken cancellationToken = default)
    {
        YtDlpInfo video = await DumpAsync(YouTubeUrls.Watch(entry.ExternalId), flatPlaylist: false, cancellationToken);

        return YouTubeTitleParser.Parse(video, entry.ExternalId);
    }

    public async Task<Result<string>> DownloadAudioAsync(
        string externalId,
        string targetDirectory,
        string fileNameWithoutExtension,
        CancellationToken cancellationToken = default)
    {
        Directory.CreateDirectory(targetDirectory);

        // Streaming takes M4A (AAC) and reads its length from the file. YouTube serves AAC as M4A for
        // almost every video, so it's only extracted; a video with only WebM/Opus audio is converted.
        List<string> arguments =
        [
            "--format", "bestaudio[ext=m4a]/bestaudio",
            "--extract-audio",
            "--audio-format", "m4a",
            // A file left from an earlier try is downloaded again, never reused half-finished.
            "--force-overwrites",
            "--no-playlist",
            "--no-warnings",
            "--no-progress",
            "--max-filesize", $"{_options.MaxFileSizeMb}M",
            "--output", Path.Combine(targetDirectory, $"{fileNameWithoutExtension}.%(ext)s"),
            "--print", "after_move:filepath",
            .. CommonArguments(),
            YouTubeUrls.Watch(externalId),
        ];

        ProcessResult result;
        try
        {
            result = await _processRunner.RunAsync(
                _options.YtDlpPath,
                arguments,
                TimeSpan.FromMinutes(_options.ProcessTimeoutMinutes),
                cancellationToken);
        }
        catch (TimeoutException ex)
        {
            _logger.LogWarning(ex, "yt-dlp timed out downloading {ExternalId}.", externalId);
            return Result.Failure<string>(AudioSourceErrors.TimedOut);
        }

        if (!result.Succeeded)
        {
            _logger.LogWarning(
                "yt-dlp exited with {ExitCode} downloading {ExternalId}: {Error}",
                result.ExitCode,
                externalId,
                result.StandardError);
            return Result.Failure<string>(YtDlpErrors.FromOutput(result.StandardError));
        }

        string? path = result.StandardOutput
            .Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .LastOrDefault();

        return path is not null && File.Exists(path)
            ? path
            : Result.Failure<string>(AudioSourceErrors.NoFile);
    }

    private async Task<YtDlpInfo> DumpAsync(
        string url,
        bool flatPlaylist,
        CancellationToken cancellationToken)
    {
        List<string> arguments =
        [
            "--dump-single-json",
            "--skip-download",
            "--no-warnings",
            flatPlaylist ? "--flat-playlist" : "--no-playlist",
            .. CommonArguments(),
            url,
        ];

        ProcessResult result = await RunAsync(arguments, cancellationToken);

        return JsonSerializer.Deserialize<YtDlpInfo>(result.StandardOutput, _jsonOptions)
            ?? throw new InvalidOperationException($"yt-dlp returned no information for {url}.");
    }

    private async Task<ProcessResult> RunAsync(
        IReadOnlyList<string> arguments,
        CancellationToken cancellationToken)
    {
        ProcessResult result = await _processRunner.RunAsync(
            _options.YtDlpPath,
            arguments,
            TimeSpan.FromMinutes(_options.ProcessTimeoutMinutes),
            cancellationToken);

        if (!result.Succeeded)
        {
            _logger.LogWarning("yt-dlp exited with {ExitCode}: {Error}", result.ExitCode, result.StandardError);
            throw new InvalidOperationException($"yt-dlp failed: {result.StandardError.Trim()}");
        }

        return result;
    }

    private List<string> CommonArguments()
    {
        List<string> arguments = ["--socket-timeout", _options.SocketTimeoutSeconds.ToString(CultureInfo.InvariantCulture)];

        if (!string.IsNullOrWhiteSpace(_options.CookiesPath))
        {
            arguments.AddRange(["--cookies", _options.CookiesPath]);
        }

        return arguments;
    }

    private static SourceListingEntry ToEntry(YtDlpInfo info, string? playlistTitle)
        => new(
            info.Id!,
            info.WebpageUrl ?? YouTubeUrls.Watch(info.Id!),
            info.Title,
            playlistTitle);

    /// <summary>YouTube Music names album playlists "Album - Title".</summary>
    private static string? CleanPlaylistTitle(string? title)
        => title is not null && title.StartsWith("Album - ", StringComparison.OrdinalIgnoreCase)
            ? title["Album - ".Length..].Trim()
            : title?.Trim();
}
