using SpotifyClone.Library.Application.Abstractions;
using SpotifyClone.Library.Application.Errors;
using SpotifyClone.Library.Domain.Aggregates.SavedPlaylists;
using SpotifyClone.Library.Domain.Aggregates.SavedPlaylists.ValueObjects;
using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Commands;
using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Primitives;
using SpotifyClone.Shared.BuildingBlocks.Application.Results;
using SpotifyClone.Shared.Kernel.IDs;

namespace SpotifyClone.Library.Application.Features.SavedPlaylists.Commands.Save;

/// <summary>Saving a playlist that is already saved succeeds and keeps its original date.</summary>
internal sealed class SavePlaylistCommandHandler(
    ILibraryUnitOfWork unit,
    ICurrentUser currentUser)
    : ICommandHandler<SavePlaylistCommand, SavePlaylistCommandResult>
{
    private readonly ILibraryUnitOfWork _unit = unit;
    private readonly ICurrentUser _currentUser = currentUser;

    public async Task<Result<SavePlaylistCommandResult>> Handle(
        SavePlaylistCommand request,
        CancellationToken cancellationToken)
    {
        if (!_currentUser.IsAuthenticated)
        {
            return Result.Failure<SavePlaylistCommandResult>(LibraryErrors.NotLoggedIn);
        }

        var userId = UserId.From(_currentUser.Id);
        var playlistId = PlaylistId.From(request.PlaylistId);

        SavedPlaylist? savedPlaylist = await _unit.SavedPlaylists.GetAsync(
            userId, playlistId, cancellationToken);
        if (savedPlaylist is null)
        {
            await _unit.SavedPlaylists.AddAsync(
                SavedPlaylist.Create(SavedPlaylistId.New(), userId, playlistId),
                cancellationToken);
        }

        return new SavePlaylistCommandResult();
    }
}
