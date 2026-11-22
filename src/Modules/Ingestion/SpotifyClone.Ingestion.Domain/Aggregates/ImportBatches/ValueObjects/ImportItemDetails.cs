using SpotifyClone.Shared.BuildingBlocks.Domain.Primitives;

namespace SpotifyClone.Ingestion.Domain.Aggregates.ImportBatches.ValueObjects;

/// <summary>What the user set for one song in the review table before pressing Save.</summary>
public sealed record ImportItemDetails(
    string Title,
    IReadOnlyCollection<string> MainArtistKeys,
    IReadOnlyCollection<string> FeaturedArtistKeys,
    string AlbumKey,
    bool IsExplicit,
    IReadOnlyCollection<Guid> GenreIds,
    IReadOnlyCollection<Guid> MoodIds)
    : ValueObject;
