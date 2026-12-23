using SpotifyClone.Library.Application.Abstractions.Data;
using SpotifyClone.Library.Application.Errors;
using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Primitives;
using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Queries;
using SpotifyClone.Shared.BuildingBlocks.Application.Pagination;
using SpotifyClone.Shared.BuildingBlocks.Application.Results;
using SpotifyClone.Shared.Kernel.IDs;

namespace SpotifyClone.Library.Application.Features.FollowedArtists.Queries.List;

internal sealed class ListFollowedArtistsQueryHandler(
    IFollowedArtistReadService followedArtistReadService,
    ICurrentUser currentUser)
    : IQueryHandler<ListFollowedArtistsQuery, FollowedArtistList>
{
    private readonly IFollowedArtistReadService _followedArtistReadService = followedArtistReadService;
    private readonly ICurrentUser _currentUser = currentUser;

    public async Task<Result<FollowedArtistList>> Handle(
        ListFollowedArtistsQuery request,
        CancellationToken cancellationToken)
    {
        if (!_currentUser.IsAuthenticated)
        {
            return Result.Failure<FollowedArtistList>(LibraryErrors.NotLoggedIn);
        }

        PagedList<FollowedArtistSummary> followedArtists = await _followedArtistReadService.ListAsync(
            UserId.From(_currentUser.Id), request.Pagination, cancellationToken);

        return new FollowedArtistList(followedArtists);
    }
}
