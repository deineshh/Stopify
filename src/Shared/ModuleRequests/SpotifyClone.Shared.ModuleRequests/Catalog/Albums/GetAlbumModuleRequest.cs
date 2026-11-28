using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Queries;

namespace SpotifyClone.Shared.ModuleRequests.Catalog.Albums;

public sealed record GetAlbumModuleRequest(
    Guid AlbumId)
    : IQuery<CatalogAlbumModuleDto>;
