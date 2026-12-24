using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Queries;
using SpotifyClone.Shared.BuildingBlocks.Application.Pagination;

namespace SpotifyClone.Library.Application.Features.SavedPlaylists.Queries.List;

public sealed record ListSavedPlaylistsQuery(
    PaginationParams Pagination)
    : IQuery<SavedPlaylistList>;
