using SpotifyClone.Shared.ModuleRequests.Catalog.Artists;

namespace SpotifyClone.Shared.ModuleRequests.Catalog.Albums;

public sealed record CatalogAlbumModuleDto(
    Guid Id,
    string Title,
    string Status,
    bool HasCover,
    DateTimeOffset? ReleaseDate,
    IReadOnlyList<CatalogArtistModuleDto> MainArtists,
    IReadOnlyList<Guid> TrackIds);
