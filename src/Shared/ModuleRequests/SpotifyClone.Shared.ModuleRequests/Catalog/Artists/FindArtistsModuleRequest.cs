using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Queries;

namespace SpotifyClone.Shared.ModuleRequests.Catalog.Artists;

/// <summary>Case-insensitive ILIKE match on the artist name: pass the name for an exact match or %name% for a partial one.</summary>
public sealed record FindArtistsModuleRequest(
    string NamePattern,
    int Limit)
    : IQuery<IReadOnlyList<CatalogArtistModuleDto>>;
