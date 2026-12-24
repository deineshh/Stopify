using SpotifyClone.Library.Application.Abstractions.Data;
using SpotifyClone.Library.Application.Errors;
using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Primitives;
using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Queries;
using SpotifyClone.Shared.BuildingBlocks.Application.Pagination;
using SpotifyClone.Shared.BuildingBlocks.Application.Results;
using SpotifyClone.Shared.Kernel.IDs;

namespace SpotifyClone.Library.Application.Features.SavedPlaylists.Queries.List;

internal sealed class ListSavedPlaylistsQueryHandler(
    ISavedPlaylistReadService savedPlaylistReadService,
    ICurrentUser currentUser)
    : IQueryHandler<ListSavedPlaylistsQuery, SavedPlaylistList>
{
    private readonly ISavedPlaylistReadService _savedPlaylistReadService = savedPlaylistReadService;
    private readonly ICurrentUser _currentUser = currentUser;

    public async Task<Result<SavedPlaylistList>> Handle(
        ListSavedPlaylistsQuery request,
        CancellationToken cancellationToken)
    {
        if (!_currentUser.IsAuthenticated)
        {
            return Result.Failure<SavedPlaylistList>(LibraryErrors.NotLoggedIn);
        }

        PagedList<SavedPlaylistSummary> savedPlaylists = await _savedPlaylistReadService.ListAsync(
            UserId.From(_currentUser.Id), request.Pagination, cancellationToken);

        return new SavedPlaylistList(savedPlaylists);
    }
}
