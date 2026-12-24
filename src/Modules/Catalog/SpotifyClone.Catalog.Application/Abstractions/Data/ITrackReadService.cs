using SpotifyClone.Catalog.Application.Features.Tracks.Queries;
using SpotifyClone.Catalog.Domain.Aggregates.Artists.ValueObjects;
using SpotifyClone.Shared.BuildingBlocks.Application.Pagination;
using SpotifyClone.Shared.Kernel.IDs;

namespace SpotifyClone.Catalog.Application.Abstractions.Data;

public interface ITrackReadService
{
    Task<bool> ExistsAsync(
        TrackId id,
        CancellationToken cancellationToken = default);

    Task<TrackDetails?> GetDetailsAsync(
        TrackId id,
        CancellationToken cancellationToken = default);

    Task<TrackSummary?> GetSummaryAsync(
        TrackId id,
        CancellationToken cancellationToken = default);

    Task<PagedList<TrackSummary>> ListAsync(
        UserId? ownerId,
        bool isAdmin,
        TrackFilterParams filters,
        PaginationParams pagination,
        CancellationToken cancellationToken = default);

    Task<IEnumerable<TrackSummary>> GetAllAsync(
        CancellationToken cancellationToken = default);

    Task<IEnumerable<TrackSummary>> GetAllByIdsAsync(
        IEnumerable<TrackId> ids,
        CancellationToken cancellationToken = default);

    /// <summary>The published tracks the artist is a main artist of, the last released first.</summary>
    Task<IReadOnlyList<Guid>> GetPublishedIdsByArtistAsync(
        ArtistId artistId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Published tracks (none of a banned artist) by how much they have in common with this one:
    /// artists count the most, then genres, then moods. The newest first among equals.
    /// </summary>
    Task<IReadOnlyList<SimilarTrack>> ListSimilarAsync(
        TrackId id,
        int limit,
        CancellationToken cancellationToken = default);
}
