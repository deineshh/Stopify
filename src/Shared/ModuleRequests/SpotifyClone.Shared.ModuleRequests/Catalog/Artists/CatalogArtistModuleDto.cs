namespace SpotifyClone.Shared.ModuleRequests.Catalog.Artists;

public sealed record CatalogArtistModuleDto(
    Guid Id,
    string Name,
    Guid? OwnerId);
