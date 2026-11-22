using SpotifyClone.Ingestion.Domain.Aggregates.ImportBatches.Exceptions;
using SpotifyClone.Shared.BuildingBlocks.Domain.Primitives;

namespace SpotifyClone.Ingestion.Domain.Aggregates.ImportBatches.ValueObjects;

/// <summary>
/// Identifies one artist or album name inside a batch. The web app builds it from the
/// normalized name, so every song that names "DESH" points at the same resolution.
/// </summary>
public sealed record ResolutionKey : StronglyTypedId<string>
{
    public const int MaxLength = 200;

    private ResolutionKey(string value)
        : base(value)
    {
    }

    public static ResolutionKey From(string value)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Length > MaxLength)
        {
            throw new InvalidImportBatchDomainException(
                $"A resolution key must be between 1 and {MaxLength} characters long.");
        }

        return new ResolutionKey(value);
    }
}
