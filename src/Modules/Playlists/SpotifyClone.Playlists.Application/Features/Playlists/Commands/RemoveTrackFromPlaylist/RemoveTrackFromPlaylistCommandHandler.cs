using SpotifyClone.Playlists.Application.Abstractions;
using SpotifyClone.Playlists.Application.Abstractions.Data;
using SpotifyClone.Playlists.Application.Errors;
using SpotifyClone.Playlists.Domain.Aggregates.Playlists;
using SpotifyClone.Playlists.Domain.Aggregates.Playlists.ValueObjects;
using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Commands;
using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Primitives;
using SpotifyClone.Shared.BuildingBlocks.Application.Auth;
using SpotifyClone.Shared.BuildingBlocks.Application.Results;
using SpotifyClone.Shared.Kernel.IDs;

namespace SpotifyClone.Playlists.Application.Features.Playlists.Commands.RemoveTrackFromPlaylist;

internal sealed class RemoveTrackFromPlaylistCommandHandler(
    IPlaylistsUnitOfWork unit,
    IPlaylistReadService playlistReadService,
    ICurrentUser currentUser)
    : ICommandHandler<RemoveTrackFromPlaylistCommand, RemoveTrackFromPlaylistCommandResult>
{
    private readonly IPlaylistsUnitOfWork _unit = unit;
    private readonly IPlaylistReadService _playlistReadService = playlistReadService;
    private readonly ICurrentUser _currentUser = currentUser;

    public async Task<Result<RemoveTrackFromPlaylistCommandResult>> Handle(
        RemoveTrackFromPlaylistCommand request,
        CancellationToken cancellationToken)
    {
        Playlist? playlist = await _unit.Playlists.GetByIdAsync(
            PlaylistId.From(request.PlaylistId), cancellationToken);
        if (playlist is null)
        {
            return Result.Failure<RemoveTrackFromPlaylistCommandResult>(PlaylistErrors.NotFound);
        }

        bool isAdmin = _currentUser.IsInRole(UserRoles.Admin);
        if ((!_currentUser.IsAuthenticated || !playlist.IsOwnerOrCollaborator(UserId.From(_currentUser.Id))) &&
            !isAdmin)
        {
            return Result.Failure<RemoveTrackFromPlaylistCommandResult>(PlaylistErrors.NotOwned);
        }

        List<Guid> trackIdsBefore = GeneratedCoverChange.TrackIdsInOrder(playlist);

        playlist.RemoveTrack(
            TrackId.From(request.TrackId),
            UserId.From(_currentUser.Id),
            isAdmin);

        await GeneratedCoverChange.QueueIfChangedAsync(
            _unit, _playlistReadService, playlist, trackIdsBefore, cancellationToken);

        return new RemoveTrackFromPlaylistCommandResult();
    }
}
