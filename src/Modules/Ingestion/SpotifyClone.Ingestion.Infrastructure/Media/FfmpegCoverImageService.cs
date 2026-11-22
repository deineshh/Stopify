using Microsoft.Extensions.Options;
using SpotifyClone.Ingestion.Application.Abstractions.Services;
using SpotifyClone.Ingestion.Infrastructure.Configuration;
using SpotifyClone.Ingestion.Infrastructure.Processes;

namespace SpotifyClone.Ingestion.Infrastructure.Media;

/// <summary>Downloads a thumbnail and crops the middle square with ffmpeg; Streaming then converts it to WebP.</summary>
internal sealed class FfmpegCoverImageService(
    HttpClient httpClient,
    IProcessRunner processRunner,
    IOptions<IngestionOptions> options)
    : ICoverImageService
{
    private const int CoverSize = 640;
    private const long MaxDownloadBytes = 10 * 1024 * 1024;

    private readonly HttpClient _httpClient = httpClient;
    private readonly IProcessRunner _processRunner = processRunner;
    private readonly IngestionOptions _options = options.Value;

    public async Task<string> DownloadSquareCoverAsync(
        string sourceUrl,
        string targetDirectory,
        CancellationToken cancellationToken = default)
    {
        Directory.CreateDirectory(targetDirectory);

        string name = $"cover-{Guid.NewGuid():N}";
        string sourcePath = Path.Combine(targetDirectory, $"{name}.source");
        string coverPath = Path.Combine(targetDirectory, $"{name}.jpg");

        using HttpResponseMessage response = await _httpClient.GetAsync(
            new Uri(sourceUrl),
            HttpCompletionOption.ResponseHeadersRead,
            cancellationToken);
        response.EnsureSuccessStatusCode();

        if (response.Content.Headers.ContentLength > MaxDownloadBytes)
        {
            throw new InvalidOperationException("The cover image is too large.");
        }

        await using (FileStream file = File.Create(sourcePath))
        {
            await response.Content.CopyToAsync(file, cancellationToken);
        }

        ProcessResult result = await _processRunner.RunAsync(
            _options.FfmpegPath,
            [
                "-y",
                "-loglevel", "error",
                "-i", sourcePath,
                "-vf", $"crop='min(iw,ih)':'min(iw,ih)',scale={CoverSize}:{CoverSize}",
                "-q:v", "2",
                coverPath,
            ],
            TimeSpan.FromMinutes(1),
            cancellationToken);

        File.Delete(sourcePath);

        if (!result.Succeeded || !File.Exists(coverPath))
        {
            throw new InvalidOperationException($"ffmpeg could not crop the cover: {result.StandardError.Trim()}");
        }

        return coverPath;
    }
}
