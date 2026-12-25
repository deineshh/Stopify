using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Queries;
using SpotifyClone.Shared.BuildingBlocks.Application.Pagination;

namespace SpotifyClone.Catalog.Application.Features.Albums.Queries.ListNewReleases;

/// <summary>What these artists have released lately, the newest first.</summary>
public sealed record ListNewReleasesQuery(
    IReadOnlyCollection<Guid> ArtistIds,
    PaginationParams Pagination)
    : IQuery<AlbumList>;
