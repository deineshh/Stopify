using SpotifyClone.Playlists.Application.Features.Playlists.Queries;
using SpotifyClone.Playlists.Domain.Aggregates.Playlists.ValueObjects;
using SpotifyClone.Shared.BuildingBlocks.Application.Pagination;
using SpotifyClone.Shared.Kernel.IDs;

namespace SpotifyClone.Playlists.Application.Abstractions.Data;

public interface IPlaylistReadService
{
    Task<PlaylistDetails?> GetDetailsAsync(
        PlaylistId id,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// The generated cover of a playlist with these tracks, in this order: the covers of the
    /// first four tracks that have one.
    /// </summary>
    Task<IReadOnlyList<Guid>> GetGeneratedCoverImageIdsAsync(
        IReadOnlyList<Guid> trackIdsInOrder,
        CancellationToken cancellationToken = default);

    Task<PagedList<PlaylistSummary>> ListAsync(
        UserId? ownerId,
        bool isAdmin,
        PlaylistFilterParams filters,
        PaginationParams pagination,
        CancellationToken cancellationToken);

    Task<IEnumerable<PlaylistSummary>> GetAllAsync(
        CancellationToken cancellationToken);

    Task<IEnumerable<PlaylistSummary>> GetAllByTracksAsync(
        IEnumerable<TrackId> trackIds,
        CancellationToken cancellationToken);
}
