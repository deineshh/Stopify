using SpotifyClone.Playlists.Application.Abstractions;
using SpotifyClone.Playlists.Application.Errors;
using SpotifyClone.Playlists.Domain.Aggregates.Playlists;
using SpotifyClone.Playlists.Domain.Aggregates.Playlists.ValueObjects;
using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Commands;
using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Primitives;
using SpotifyClone.Shared.BuildingBlocks.Application.Auth;
using SpotifyClone.Shared.BuildingBlocks.Application.Results;

namespace SpotifyClone.Playlists.Application.Features.Playlists.Commands.UnlinkCover;

/// <summary>Removes the custom cover; the playlist goes back to its generated cover.</summary>
internal sealed class UnlinkCoverFromPlaylistCommandHandler(
    IPlaylistsUnitOfWork unit,
    ICurrentUser currentUser)
    : ICommandHandler<UnlinkCoverFromPlaylistCommand, UnlinkCoverFromPlaylistCommandResult>
{
    private readonly IPlaylistsUnitOfWork _unit = unit;
    private readonly ICurrentUser _currentUser = currentUser;

    public async Task<Result<UnlinkCoverFromPlaylistCommandResult>> Handle(
        UnlinkCoverFromPlaylistCommand request,
        CancellationToken cancellationToken)
    {
        Playlist? playlist = await _unit.Playlists.GetByIdAsync(
            PlaylistId.From(request.PlaylistId),
            cancellationToken);
        if (playlist is null)
        {
            return Result.Failure<UnlinkCoverFromPlaylistCommandResult>(PlaylistErrors.NotFound);
        }

        if ((!_currentUser.IsAuthenticated || playlist.OwnerId.Value != _currentUser.Id) &&
            !_currentUser.IsInRole(UserRoles.Admin))
        {
            return Result.Failure<UnlinkCoverFromPlaylistCommandResult>(PlaylistErrors.NotOwned);
        }

        playlist.UnlinkCover();

        return new UnlinkCoverFromPlaylistCommandResult();
    }
}
