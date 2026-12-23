using SpotifyClone.Library.Application.Abstractions;
using SpotifyClone.Library.Application.Errors;
using SpotifyClone.Library.Domain.Aggregates.FollowedArtists;
using SpotifyClone.Library.Domain.Aggregates.FollowedArtists.ValueObjects;
using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Commands;
using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Primitives;
using SpotifyClone.Shared.BuildingBlocks.Application.Results;
using SpotifyClone.Shared.Kernel.IDs;

namespace SpotifyClone.Library.Application.Features.FollowedArtists.Commands.Unfollow;

/// <summary>Unfollowing an artist who isn't followed succeeds: either way they're not in the library.</summary>
internal sealed class UnfollowArtistCommandHandler(
    ILibraryUnitOfWork unit,
    ICurrentUser currentUser)
    : ICommandHandler<UnfollowArtistCommand, UnfollowArtistCommandResult>
{
    private readonly ILibraryUnitOfWork _unit = unit;
    private readonly ICurrentUser _currentUser = currentUser;

    public async Task<Result<UnfollowArtistCommandResult>> Handle(
        UnfollowArtistCommand request,
        CancellationToken cancellationToken)
    {
        if (!_currentUser.IsAuthenticated)
        {
            return Result.Failure<UnfollowArtistCommandResult>(LibraryErrors.NotLoggedIn);
        }

        FollowedArtist? followedArtist = await _unit.FollowedArtists.GetAsync(
            UserId.From(_currentUser.Id), ArtistId.From(request.ArtistId), cancellationToken);
        if (followedArtist is not null)
        {
            await _unit.FollowedArtists.DeleteAsync(followedArtist, cancellationToken);
        }

        return new UnfollowArtistCommandResult();
    }
}
