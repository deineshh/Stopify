namespace SpotifyClone.Ingestion.Application.Abstractions.Providers;

/// <summary>Downloads a song's audio. Kept apart from metadata so a metadata-only source (Spotify) can pair with another audio source.</summary>
public interface IAudioSourceProvider
{
    string Provider { get; }

    /// <summary>Downloads the best audio into the directory and returns the file's full path.</summary>
    Task<string> DownloadAudioAsync(
        string externalId,
        string targetDirectory,
        string fileNameWithoutExtension,
        CancellationToken cancellationToken = default);
}
