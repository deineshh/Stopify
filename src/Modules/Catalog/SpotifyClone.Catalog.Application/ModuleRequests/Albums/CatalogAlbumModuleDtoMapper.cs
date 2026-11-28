using SpotifyClone.Catalog.Application.Features.Albums.Queries;
using SpotifyClone.Catalog.Application.Features.Artists.Queries;
using SpotifyClone.Shared.ModuleRequests.Catalog.Albums;
using SpotifyClone.Shared.ModuleRequests.Catalog.Artists;

namespace SpotifyClone.Catalog.Application.ModuleRequests.Albums;

internal static class CatalogAlbumModuleDtoMapper
{
    public static CatalogAlbumModuleDto ToModuleDto(this AlbumDetails album)
        => new(
            album.Id,
            album.Title,
            album.Status,
            album.Cover is not null,
            album.ReleaseDate,
            ToModuleDtos(album.MainArtists),
            [.. album.Tracks.OrderBy(t => t.Position).Select(t => t.Id)]);

    public static CatalogAlbumModuleDto ToModuleDto(this AlbumSummary album)
        => new(
            album.Id,
            album.Title,
            album.Status,
            album.Cover is not null,
            album.ReleaseDateUtc,
            ToModuleDtos(album.MainArtists),
            []);

    private static IReadOnlyList<CatalogArtistModuleDto> ToModuleDtos(IEnumerable<ArtistSummary> artists)
        => [.. artists.Select(a => new CatalogArtistModuleDto(a.Id, a.Name, a.OwnerId))];
}
