namespace SpotifyClone.Ingestion.Application.Abstractions.Providers.Models;

/// <summary>A song as the source describes it, already cleaned up into title, artists and album.</summary>
public sealed record SourceTrackMetadata(
    string ExternalId,
    string Url,
    string Title,
    IReadOnlyList<string> MainArtists,
    IReadOnlyList<string> FeaturedArtists,
    string? AlbumTitle,
    DateOnly? ReleaseDate,
    TimeSpan? Duration,
    string? ThumbnailUrl);
