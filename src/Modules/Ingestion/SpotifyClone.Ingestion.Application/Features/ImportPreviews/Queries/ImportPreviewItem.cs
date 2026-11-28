using SpotifyClone.Ingestion.Application.Features.ImportBatches.Queries;

namespace SpotifyClone.Ingestion.Application.Features.ImportPreviews.Queries;

public sealed record ImportPreviewItem(
    string Provider,
    string ExternalId,
    string Url,
    int Order,
    string Title,
    IReadOnlyList<string> MainArtists,
    IReadOnlyList<string> FeaturedArtists,
    string AlbumTitle,
    DateOnly? ReleaseDate,
    int? DurationSeconds,
    string? ThumbnailUrl,
    PreviousImport? PreviousImport);
