using SpotifyClone.Ingestion.Application.Abstractions.Providers.Models;

namespace SpotifyClone.Ingestion.Application.Abstractions.Providers;

/// <summary>Reads what songs a link points at. One implementation per external source (YouTube now, Spotify later).</summary>
public interface IMetadataProvider
{
    string Provider { get; }

    bool CanHandle(Uri url);

    /// <summary>The videos behind a link, in order: one for a video link, many for a playlist.</summary>
    Task<SourceListing> ListAsync(
        Uri url,
        CancellationToken cancellationToken = default);

    Task<SourceTrackMetadata> ReadTrackAsync(
        SourceListingEntry entry,
        CancellationToken cancellationToken = default);
}
