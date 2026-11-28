using SpotifyClone.Ingestion.Domain.Aggregates.ImportBatches.Exceptions;
using SpotifyClone.Shared.BuildingBlocks.Domain.Primitives;

namespace SpotifyClone.Ingestion.Domain.Aggregates.ImportBatches.ValueObjects;

/// <summary>Where a song comes from: the provider and the provider's own ID (a YouTube video ID).</summary>
public sealed record ImportSource : ValueObject
{
    public const string YouTube = "youtube";
    public const int MaxExternalIdLength = 64;

    private static readonly string[] _supportedProviders = [YouTube];

    public string Provider { get; }
    public string ExternalId { get; }

    private ImportSource(string provider, string externalId)
    {
        Provider = provider;
        ExternalId = externalId;
    }

    public static ImportSource Create(string provider, string externalId)
    {
        if (!_supportedProviders.Contains(provider))
        {
            throw new InvalidImportSourceDomainException($"Unsupported import provider: {provider}.");
        }

        if (string.IsNullOrWhiteSpace(externalId) || externalId.Length > MaxExternalIdLength)
        {
            throw new InvalidImportSourceDomainException(
                $"The source ID must be between 1 and {MaxExternalIdLength} characters long.");
        }

        return new ImportSource(provider, externalId);
    }
}
