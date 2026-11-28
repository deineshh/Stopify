using SpotifyClone.Shared.BuildingBlocks.Domain.Primitives;

namespace SpotifyClone.Ingestion.Domain.Aggregates.ImportBatches.ValueObjects;

/// <summary>Where an album's cover comes from: an image the user already uploaded, or a thumbnail URL to download.</summary>
public sealed record AlbumCoverSource(
    Guid? ImageId,
    string? SourceUrl)
    : ValueObject;
