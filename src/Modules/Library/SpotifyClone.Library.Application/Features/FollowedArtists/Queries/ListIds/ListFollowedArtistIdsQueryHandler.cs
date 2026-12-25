using SpotifyClone.Library.Application.Abstractions.Data;
using SpotifyClone.Library.Application.Errors;
using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Primitives;
using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Queries;
using SpotifyClone.Shared.BuildingBlocks.Application.Results;
using SpotifyClone.Shared.Kernel.IDs;

namespace SpotifyClone.Library.Application.Features.FollowedArtists.Queries.ListIds;

internal sealed class ListFollowedArtistIdsQueryHandler(
    IFollowedArtistReadService followedArtistReadService,
    ICurrentUser currentUser)
    : IQueryHandler<ListFollowedArtistIdsQuery, FollowedArtistIds>
{
    private readonly IFollowedArtistReadService _followedArtistReadService = followedArtistReadService;
    private readonly ICurrentUser _currentUser = currentUser;

    public async Task<Result<FollowedArtistIds>> Handle(
        ListFollowedArtistIdsQuery request,
        CancellationToken cancellationToken)
    {
        if (!_currentUser.IsAuthenticated)
        {
            return Result.Failure<FollowedArtistIds>(LibraryErrors.NotLoggedIn);
        }

        IReadOnlyList<Guid> artistIds = await _followedArtistReadService.ListIdsAsync(
            UserId.From(_currentUser.Id), cancellationToken);

        return new FollowedArtistIds(artistIds);
    }
}
