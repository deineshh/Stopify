using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Queries;
using SpotifyClone.Shared.BuildingBlocks.Application.Pagination;

namespace SpotifyClone.Library.Application.Features.SavedAlbums.Queries.List;

public sealed record ListSavedAlbumsQuery(
    PaginationParams Pagination)
    : IQuery<SavedAlbumList>;
