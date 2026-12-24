using SpotifyClone.Shared.BuildingBlocks.Application.Results;
using SpotifyClone.Shared.Kernel.Contracts.Catalog;

namespace SpotifyClone.Search.Application.Abstractions.Clients;

public interface ICatalogModuleSearchClient
{
    Task<Result<IReadOnlyList<GenreSharedDto>>> GetAllGenresAsync(
        CancellationToken cancellationToken = default);

    Task<Result<IReadOnlyList<MoodSharedDto>>> GetAllMoodsAsync(
        CancellationToken cancellationToken = default);

    Task<Result<IReadOnlyList<ArtistSharedDto>>> GetAllArtistsAsync(
        CancellationToken cancellationToken = default);

    Task<Result<IReadOnlyList<AlbumSharedDto>>> GetAllAlbumsAsync(
        CancellationToken cancellationToken = default);

    Task<Result<IReadOnlyList<TrackSharedDto>>> GetAllTracksAsync(
        CancellationToken cancellationToken = default);
}
