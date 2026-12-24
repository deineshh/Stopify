using SpotifyClone.Shared.BuildingBlocks.Application.Pagination;

namespace SpotifyClone.Library.Application.Features.SavedPlaylists.Queries;

public sealed record SavedPlaylistList(
    PagedList<SavedPlaylistSummary> SavedPlaylists);
