using SpotifyClone.Ingestion.Domain.Aggregates.ImportBatches.Rules;
using SpotifyClone.Ingestion.Domain.Aggregates.ImportBatches.ValueObjects;
using SpotifyClone.Shared.BuildingBlocks.Domain.Primitives;

namespace SpotifyClone.Ingestion.Domain.Aggregates.ImportBatches.Entities;

/// <summary>How one artist name of the batch is resolved: an existing Catalog artist or a new one to create.</summary>
public sealed class ArtistResolution : Entity<ResolutionKey, string>
{
    public string DisplayName { get; private set; } = null!;
    public Guid? ExistingArtistId { get; private set; }
    public string? NewName { get; private set; }
    public Guid? CreatedArtistId { get; private set; }

    public Guid? ArtistId
        => ExistingArtistId ?? CreatedArtistId;

    public bool NeedsCreation
        => ExistingArtistId is null && CreatedArtistId is null;

    public static ArtistResolution ForExisting(ResolutionKey key, Guid artistId, string name)
        => new(key, artistId, null, name);

    public static ArtistResolution ForNew(ResolutionKey key, string name)
    {
        ImportBatchRules.ValidateText(name, ImportBatchRules.ArtistNameMaxLength, "Artist name");

        return new ArtistResolution(key, null, name.Trim(), name.Trim());
    }

    internal void MarkCreated(Guid artistId)
        => CreatedArtistId ??= artistId;

    private ArtistResolution(ResolutionKey key, Guid? existingArtistId, string? newName, string displayName)
        : base(key)
    {
        ExistingArtistId = existingArtistId;
        NewName = newName;
        DisplayName = displayName;
    }

    private ArtistResolution()
    {
    }
}
