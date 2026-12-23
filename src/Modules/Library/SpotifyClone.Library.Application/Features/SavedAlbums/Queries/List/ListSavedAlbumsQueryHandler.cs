using SpotifyClone.Library.Application.Abstractions.Data;
using SpotifyClone.Library.Application.Errors;
using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Primitives;
using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Queries;
using SpotifyClone.Shared.BuildingBlocks.Application.Pagination;
using SpotifyClone.Shared.BuildingBlocks.Application.Results;
using SpotifyClone.Shared.Kernel.IDs;

namespace SpotifyClone.Library.Application.Features.SavedAlbums.Queries.List;

internal sealed class ListSavedAlbumsQueryHandler(
    ISavedAlbumReadService savedAlbumReadService,
    ICurrentUser currentUser)
    : IQueryHandler<ListSavedAlbumsQuery, SavedAlbumList>
{
    private readonly ISavedAlbumReadService _savedAlbumReadService = savedAlbumReadService;
    private readonly ICurrentUser _currentUser = currentUser;

    public async Task<Result<SavedAlbumList>> Handle(
        ListSavedAlbumsQuery request,
        CancellationToken cancellationToken)
    {
        if (!_currentUser.IsAuthenticated)
        {
            return Result.Failure<SavedAlbumList>(LibraryErrors.NotLoggedIn);
        }

        PagedList<SavedAlbumSummary> savedAlbums = await _savedAlbumReadService.ListAsync(
            UserId.From(_currentUser.Id), request.Pagination, cancellationToken);

        return new SavedAlbumList(savedAlbums);
    }
}
