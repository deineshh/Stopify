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

namespace SpotifyClone.Playlists.Application.Features.Playlists.Commands.AddTracks;

internal sealed class AddTracksToPlaylistCommandHandler(
    IPlaylistsUnitOfWork unit,
    IPlaylistReadService playlistReadService,
    ICurrentUser currentUser)
    : ICommandHandler<AddTracksToPlaylistCommand, AddTracksToPlaylistCommandResult>
{
    private readonly IPlaylistsUnitOfWork _unit = unit;
    private readonly IPlaylistReadService _playlistReadService = playlistReadService;
    private readonly ICurrentUser _currentUser = currentUser;

    public async Task<Result<AddTracksToPlaylistCommandResult>> Handle(
        AddTracksToPlaylistCommand request,
        CancellationToken cancellationToken)
    {
        Playlist? playlist = await _unit.Playlists.GetByIdAsync(
            PlaylistId.From(request.PlaylistId), cancellationToken);
        if (playlist is null)
        {
            return Result.Failure<AddTracksToPlaylistCommandResult>(PlaylistErrors.NotFound);
        }

        bool isAdmin = _currentUser.IsInRole(UserRoles.Admin);
        if ((!_currentUser.IsAuthenticated || !playlist.IsOwnerOrCollaborator(UserId.From(_currentUser.Id))) &&
            !isAdmin)
        {
            return Result.Failure<AddTracksToPlaylistCommandResult>(PlaylistErrors.NotOwned);
        }

        IReadOnlySet<Guid> publishedIds = await _unit.TrackReferences.GetPublishedAsync(
            request.TrackIds, cancellationToken);

        List<Guid> trackIdsBefore = GeneratedCoverChange.TrackIdsInOrder(playlist);

        int addedCount = playlist.AddTracks(
            request.TrackIds.Where(publishedIds.Contains).Select(id => TrackId.From(id)),
            UserId.From(_currentUser.Id),
            isAdmin);

        await GeneratedCoverChange.QueueIfChangedAsync(
            _unit, _playlistReadService, playlist, trackIdsBefore, cancellationToken);

        return new AddTracksToPlaylistCommandResult(addedCount);
    }
}
