using SpotifyClone.Shared.BuildingBlocks.Application.Results;
using SpotifyClone.Shared.ModuleRequests.Catalog.Albums;
using SpotifyClone.Shared.ModuleRequests.Catalog.Artists;

namespace SpotifyClone.Ingestion.Application.Abstractions.Clients;

/// <summary>
/// The Catalog operations an import needs. Calls run as the current user,
/// so Catalog's own ownership rules decide what an import may do.
/// </summary>
public interface ICatalogModuleIngestionClient
{
    Task<Result<IReadOnlyList<CatalogArtistModuleDto>>> FindArtistsAsync(
        string namePattern,
        int limit,
        CancellationToken cancellationToken = default);

    Task<Result<IReadOnlyList<CatalogAlbumModuleDto>>> FindAlbumsAsync(
        string titlePattern,
        int limit,
        CancellationToken cancellationToken = default);

    Task<Result<CatalogAlbumModuleDto>> GetAlbumAsync(
        Guid albumId,
        CancellationToken cancellationToken = default);

    Task<Result<Guid>> CreateArtistAsync(
        string name,
        CancellationToken cancellationToken = default);

    Task<Result<Guid>> CreateAlbumAsync(
        string title,
        IReadOnlyList<Guid> mainArtistIds,
        CancellationToken cancellationToken = default);

    Task<Result> LinkAlbumCoverAsync(
        Guid albumId,
        CoverImage cover,
        CancellationToken cancellationToken = default);

    Task<Result> UnpublishAlbumAsync(
        Guid albumId,
        CancellationToken cancellationToken = default);

    Task<Result> PublishAlbumAsync(
        Guid albumId,
        DateTimeOffset releaseDate,
        CancellationToken cancellationToken = default);

    Task<Result<Guid>> CreateTrackAsync(
        NewTrack track,
        CancellationToken cancellationToken = default);

    Task<Result> DeleteTrackAsync(
        Guid trackId,
        CancellationToken cancellationToken = default);
}

public sealed record CoverImage(
    Guid ImageId,
    int Width,
    int Height,
    string FileType,
    long SizeInBytes);

public sealed record NewTrack(
    string Title,
    bool IsExplicit,
    Guid AlbumId,
    IReadOnlyList<Guid> MainArtistIds,
    IReadOnlyList<Guid> FeaturedArtistIds,
    IReadOnlyList<Guid> GenreIds,
    IReadOnlyList<Guid> MoodIds);
