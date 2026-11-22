namespace SpotifyClone.Ingestion.Application.Abstractions.Providers.Models;

public sealed record SourceListing(
    string? PlaylistTitle,
    IReadOnlyList<SourceListingEntry> Entries);

public sealed record SourceListingEntry(
    string ExternalId,
    string Url,
    string? Title,
    string? PlaylistTitle);
