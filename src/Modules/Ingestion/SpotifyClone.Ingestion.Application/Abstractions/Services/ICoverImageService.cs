namespace SpotifyClone.Ingestion.Application.Abstractions.Services;

public interface ICoverImageService
{
    /// <summary>Downloads an image (a 16:9 video thumbnail) and crops it to a centered square. Returns the file's full path.</summary>
    Task<string> DownloadSquareCoverAsync(
        string sourceUrl,
        string targetDirectory,
        CancellationToken cancellationToken = default);
}
