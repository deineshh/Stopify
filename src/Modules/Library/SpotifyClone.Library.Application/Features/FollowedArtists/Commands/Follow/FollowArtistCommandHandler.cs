using SpotifyClone.Library.Application.Abstractions;
using SpotifyClone.Library.Application.Errors;
using SpotifyClone.Library.Domain.Aggregates.FollowedArtists;
using SpotifyClone.Library.Domain.Aggregates.FollowedArtists.ValueObjects;
using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Commands;
using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Primitives;
using SpotifyClone.Shared.BuildingBlocks.Application.Results;
using SpotifyClone.Shared.Kernel.IDs;

namespace SpotifyClone.Library.Application.Features.FollowedArtists.Commands.Follow;

/// <summary>Following an artist who is already followed succeeds and keeps the original date.</summary>
internal sealed class FollowArtistCommandHandler(
    ILibraryUnitOfWork unit,
    ICurrentUser currentUser)
    : ICommandHandler<FollowArtistCommand, FollowArtistCommandResult>
{
    private readonly ILibraryUnitOfWork _unit = unit;
    private readonly ICurrentUser _currentUser = currentUser;

    public async Task<Result<FollowArtistCommandResult>> Handle(
        FollowArtistCommand request,
        CancellationToken cancellationToken)
    {
        if (!_currentUser.IsAuthenticated)
        {
            return Result.Failure<FollowArtistCommandResult>(LibraryErrors.NotLoggedIn);
        }

        var userId = UserId.From(_currentUser.Id);
        var artistId = ArtistId.From(request.ArtistId);

        FollowedArtist? followedArtist = await _unit.FollowedArtists.GetAsync(
            userId, artistId, cancellationToken);
        if (followedArtist is null)
        {
            await _unit.FollowedArtists.AddAsync(
                FollowedArtist.Create(FollowedArtistId.New(), userId, artistId),
                cancellationToken);
        }

        return new FollowArtistCommandResult();
    }
}
