using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Options;
using SpotifyClone.Catalog.Application.Abstractions.Providers;
using SpotifyClone.Catalog.Application.Abstractions.Providers.Models;
using SpotifyClone.Catalog.Domain.Aggregates.Lyrics.ValueObjects;
using SpotifyClone.Catalog.Infrastructure.Configuration;

namespace SpotifyClone.Catalog.Infrastructure.Providers.LrcLib;

/// <summary>
/// Lyrics from LRCLIB (https://lrclib.net), a free and open database that people fill together.
/// Asks for exactly this song first, which is what LRCLIB prefers, and searches if it isn't there.
/// </summary>
internal sealed class LrcLibLyricsProvider(
    HttpClient httpClient,
    IOptions<LyricsOptions> options)
    : ILyricsProvider
{
    private const string Name = "LRCLIB";

    /// <summary>LRCLIB often knows a song under one of its artists only.</summary>
    private const int MaxArtists = 2;

    private readonly HttpClient _httpClient = httpClient;
    private readonly TimeSpan _timeout = TimeSpan.FromSeconds(options.Value.TimeoutSeconds);

    public async Task<FoundLyrics?> FindAsync(
        SongToFind song,
        CancellationToken cancellationToken = default)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(_timeout);

        try
        {
            return await GetAsync(song, timeout.Token) ?? await SearchAsync(song, timeout.Token);
        }
        catch (Exception ex) when (
            ex is HttpRequestException or JsonException ||
            ex is OperationCanceledException && !cancellationToken.IsCancellationRequested)
        {
            throw new LyricsProviderUnavailableException($"{Name} gave no answer about \"{song.Title}\".", ex);
        }
    }

    private async Task<FoundLyrics?> GetAsync(
        SongToFind song,
        CancellationToken cancellationToken)
    {
        LrcLibTrack? track = await RequestAsync<LrcLibTrack>(
            "api/get",
            [
                ("track_name", song.Title),
                ("artist_name", song.Artists[0]),
                ("album_name", song.Album),
                ("duration", song.Duration?.TotalSeconds.ToString("0", CultureInfo.InvariantCulture)),
            ],
            cancellationToken);

        return track is null ? null : ToFoundLyrics(track, isSameRecording: true);
    }

    private async Task<FoundLyrics?> SearchAsync(
        SongToFind song,
        CancellationToken cancellationToken)
    {
        foreach (string artist in song.Artists.Take(MaxArtists))
        {
            List<LrcLibTrack> tracks = await RequestAsync<List<LrcLibTrack>>(
                "api/search",
                [
                    ("track_name", SongNames.CleanTitle(song.Title)),
                    ("artist_name", artist),
                ],
                cancellationToken) ?? [];

            FoundLyrics? found = LrcLibMatcher.Rank(song, tracks)
                .Select(t => ToFoundLyrics(t, LrcLibMatcher.IsSameRecording(song, t)))
                .FirstOrDefault(lyrics => lyrics is not null);
            if (found is not null)
            {
                return found;
            }
        }

        return null;
    }

    private async Task<T?> RequestAsync<T>(
        string path,
        (string Name, string? Value)[] parameters,
        CancellationToken cancellationToken)
    {
        string query = string.Join('&', parameters
            .Where(p => !string.IsNullOrWhiteSpace(p.Value))
            .Select(p => $"{p.Name}={Uri.EscapeDataString(p.Value!)}"));

        using HttpResponseMessage response = await _httpClient.GetAsync(
            new Uri($"{path}?{query}", UriKind.Relative),
            cancellationToken);

        // It doesn't know the song, or can't look for one like that (e.g. longer than an hour).
        if (response.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.BadRequest)
        {
            return default;
        }

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<T>(cancellationToken);
    }

    /// <summary>
    /// The times only fit the recording they were made for; the words are the same in others.
    /// Returns <see langword="null"/> when nothing usable is left.
    /// </summary>
    private static FoundLyrics? ToFoundLyrics(LrcLibTrack track, bool isSameRecording)
    {
        if (track.Instrumental)
        {
            return new FoundLyrics(Name, []);
        }

        IReadOnlyList<LyricsLine> lines = isSameRecording ? LrcParser.ParseSynced(track.SyncedLyrics) : [];
        if (lines.Count == 0)
        {
            lines = LrcParser.ParsePlain(track.PlainLyrics);
        }

        return lines.Count == 0 ? null : new FoundLyrics(Name, lines);
    }
}
