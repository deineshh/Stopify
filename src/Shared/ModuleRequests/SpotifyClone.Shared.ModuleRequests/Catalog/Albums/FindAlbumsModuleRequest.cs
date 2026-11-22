using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Queries;

namespace SpotifyClone.Shared.ModuleRequests.Catalog.Albums;

/// <summary>Case-insensitive ILIKE match on the album title, limited to albums the current user may see.</summary>
public sealed record FindAlbumsModuleRequest(
    string TitlePattern,
    int Limit)
    : IQuery<IReadOnlyList<CatalogAlbumModuleDto>>;
