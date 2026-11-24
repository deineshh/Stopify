using SpotifyClone.Shared.BuildingBlocks.Application.Results;

namespace SpotifyClone.Ingestion.Application.Abstractions.Providers;

/// <summary>Downloads a song's audio. Kept apart from metadata so a metadata-only source (Spotify) can pair with another audio source.</summary>
public interface IAudioSourceProvider
{
    string Provider { get; }

    /// <summary>
    /// Downloads the best audio into the directory and returns the file's full path, or the reasons it
    /// couldn't (see <c>AudioSourceErrors</c>), with the downloader's own output as a further error.
    /// </summary>
    Task<Result<string>> DownloadAudioAsync(
        string externalId,
        string targetDirectory,
        string fileNameWithoutExtension,
        CancellationToken cancellationToken = default);
}
