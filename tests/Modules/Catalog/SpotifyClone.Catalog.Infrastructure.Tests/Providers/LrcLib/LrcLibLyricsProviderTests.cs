using System.Net;
using System.Text;
using FluentAssertions;
using Microsoft.Extensions.Options;
using SpotifyClone.Catalog.Application.Abstractions.Providers;
using SpotifyClone.Catalog.Application.Abstractions.Providers.Models;
using SpotifyClone.Catalog.Domain.Aggregates.Lyrics.ValueObjects;
using SpotifyClone.Catalog.Infrastructure.Configuration;
using SpotifyClone.Catalog.Infrastructure.Providers.LrcLib;

namespace SpotifyClone.Catalog.Infrastructure.Tests.Providers.LrcLib;

public sealed class LrcLibLyricsProviderTests : IDisposable
{
    private const string Unknown = """{"code":404,"name":"TrackNotFound","message":"Failed to find specified track"}""";

    private static readonly SongToFind _song = new(
        "Paper & Moon (Official Video)", ["Someone", "Another"], "First Album", TimeSpan.FromSeconds(180.4));

    private readonly StubHandler _handler = new();
    private readonly HttpClient _httpClient;
    private readonly LrcLibLyricsProvider _provider;

    public LrcLibLyricsProviderTests()
    {
        _httpClient = new HttpClient(_handler) { BaseAddress = new Uri("https://lyrics.test/") };
        _provider = new LrcLibLyricsProvider(
            _httpClient,
            Options.Create(new LyricsOptions { TimeoutSeconds = 1 }));
    }

    public void Dispose()
    {
        _httpClient.Dispose();
        _handler.Dispose();
    }

    [Fact]
    public async Task FindAsync_Should_AskForExactlyThisSong()
    {
        // Arrange
        _handler.Answer("/api/get", """
            {
                "id": 1, "trackName": "Paper & Moon", "artistName": "Someone", "albumName": "First Album",
                "duration": 181.0, "instrumental": false, "hasWordSync": false,
                "plainLyrics": "A line", "syncedLyrics": "[00:01.00] A line", "lyricsfile": null
            }
            """);

        // Act
        FoundLyrics? found = await _provider.FindAsync(_song);

        // Assert
        found!.Provider.Should().Be("LRCLIB");
        found.Lines.Should().Equal(new LyricsLine("A line", 1000));
        _handler.Requests.Should().Equal(
            "/api/get?track_name=Paper%20%26%20Moon%20%28Official%20Video%29&artist_name=Someone&album_name=First%20Album&duration=180");
    }

    [Fact]
    public async Task FindAsync_Should_SearchForEachArtist_When_SongIsUnknown()
    {
        // Arrange
        _handler.Answer("/api/search?track_name=Paper%20%26%20Moon&artist_name=Another", $"[{Track(180)}]");

        // Act
        FoundLyrics? found = await _provider.FindAsync(_song);

        // Assert
        found!.Lines.Should().Equal(new LyricsLine("A line", 1000));
        _handler.Requests.Skip(1).Should().Equal(
            "/api/search?track_name=Paper%20%26%20Moon&artist_name=Someone",
            "/api/search?track_name=Paper%20%26%20Moon&artist_name=Another");
    }

    [Fact]
    public async Task FindAsync_Should_LeaveOutTimes_When_TheyAreOfAnotherRecording()
    {
        // Arrange
        _handler.Answer("/api/search", $"[{Track(200)}]");

        // Act
        FoundLyrics? found = await _provider.FindAsync(_song);

        // Assert
        found!.Lines.Should().Equal(new LyricsLine("A line", null));
    }

    [Fact]
    public async Task FindAsync_Should_SearchOn_When_TheSongHasNoUsableLyrics()
    {
        // Arrange
        _handler.Answer("/api/get", Track(180, lyrics: "null"));
        _handler.Answer("/api/search", $"[{Track(180, lyrics: "null")}, {Track(181)}]");

        // Act
        FoundLyrics? found = await _provider.FindAsync(_song);

        // Assert
        found!.Lines.Should().ContainSingle();
    }

    [Fact]
    public async Task FindAsync_Should_TellWhenSongIsInstrumental()
    {
        // Arrange
        _handler.Answer("/api/get", Track(180, lyrics: "null", instrumental: "true"));

        // Act
        FoundLyrics? found = await _provider.FindAsync(_song);

        // Assert
        found!.IsInstrumental.Should().BeTrue();
    }

    [Fact]
    public async Task FindAsync_Should_ReturnNull_When_NobodyHasTheLyrics()
        => (await _provider.FindAsync(_song)).Should().BeNull();

    [Fact]
    public async Task FindAsync_Should_ReturnNull_When_SearchIsRefused()
    {
        // Arrange
        _handler.Answer("/api", "{}", HttpStatusCode.BadRequest);

        // Assert
        (await _provider.FindAsync(_song)).Should().BeNull();
    }

    [Theory]
    [InlineData(HttpStatusCode.TooManyRequests, "")]
    [InlineData(HttpStatusCode.ServiceUnavailable, "")]
    [InlineData(HttpStatusCode.OK, "<html>Be right back</html>")]
    public async Task FindAsync_Should_ThrowException_When_AnswerSaysNothing(HttpStatusCode status, string body)
    {
        // Arrange
        _handler.Answer("/api/get", body, status);

        // Act
        Func<Task> act = () => _provider.FindAsync(_song);

        // Assert
        await act.Should().ThrowAsync<LyricsProviderUnavailableException>();
    }

    [Fact]
    public async Task FindAsync_Should_ThrowException_When_NoAnswerComesInTime()
    {
        // Arrange
        _handler.Delay = TimeSpan.FromMinutes(1);

        // Act
        Func<Task> act = () => _provider.FindAsync(_song);

        // Assert
        await act.Should().ThrowAsync<LyricsProviderUnavailableException>();
    }

    [Fact]
    public async Task FindAsync_Should_JustStop_When_Cancelled()
    {
        // Arrange
        using var cancellation = new CancellationTokenSource();
        await cancellation.CancelAsync();

        // Act
        Func<Task> act = () => _provider.FindAsync(_song, cancellation.Token);

        // Assert
        await act.Should().ThrowAsync<OperationCanceledException>();
    }

    private static string Track(
        double duration,
        string lyrics = "\"[00:01.00] A line\"",
        string instrumental = "false")
        => $$"""
            {
                "trackName": "Paper & Moon (feat. Guest)", "artistName": "Another", "duration": {{duration}},
                "instrumental": {{instrumental}},
                "plainLyrics": {{lyrics.Replace("[00:01.00] ", "", StringComparison.Ordinal)}}, "syncedLyrics": {{lyrics}}
            }
            """;

    /// <summary>Answers requests that start with a path, the last one given first; everything else is unknown.</summary>
    private sealed class StubHandler : HttpMessageHandler
    {
        private readonly List<(string Path, string Body, HttpStatusCode Status)> _answers = [];

        public List<string> Requests { get; } = [];

        public TimeSpan Delay { get; set; }

        public void Answer(string path, string body, HttpStatusCode status = HttpStatusCode.OK)
            => _answers.Insert(0, (path, body, status));

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            await Task.Delay(Delay, cancellationToken);

            string path = request.RequestUri!.PathAndQuery;
            Requests.Add(path);

            (string? match, string body, HttpStatusCode status) = _answers.Find(
                a => path.StartsWith(a.Path, StringComparison.Ordinal));

            return new HttpResponseMessage(match is null ? HttpStatusCode.NotFound : status)
            {
                Content = new StringContent(match is null ? Unknown : body, Encoding.UTF8, "application/json"),
            };
        }
    }
}
