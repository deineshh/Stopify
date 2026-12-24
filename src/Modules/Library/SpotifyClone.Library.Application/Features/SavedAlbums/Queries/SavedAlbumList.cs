using SpotifyClone.Shared.BuildingBlocks.Application.Pagination;

namespace SpotifyClone.Library.Application.Features.SavedAlbums.Queries;

public sealed record SavedAlbumList(
    PagedList<SavedAlbumSummary> SavedAlbums);
