using SpotifyClone.Library.Application.Abstractions;
using SpotifyClone.Library.Application.Errors;
using SpotifyClone.Library.Domain.Aggregates.SavedPlaylists;
using SpotifyClone.Library.Domain.Aggregates.SavedPlaylists.ValueObjects;
using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Commands;
using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Primitives;
using SpotifyClone.Shared.BuildingBlocks.Application.Results;
using SpotifyClone.Shared.Kernel.IDs;

namespace SpotifyClone.Library.Application.Features.SavedPlaylists.Commands.Remove;

/// <summary>Removing a playlist that isn't saved succeeds: either way it's not in the library.</summary>
internal sealed class RemoveSavedPlaylistCommandHandler(
    ILibraryUnitOfWork unit,
    ICurrentUser currentUser)
    : ICommandHandler<RemoveSavedPlaylistCommand, RemoveSavedPlaylistCommandResult>
{
    private readonly ILibraryUnitOfWork _unit = unit;
    private readonly ICurrentUser _currentUser = currentUser;

    public async Task<Result<RemoveSavedPlaylistCommandResult>> Handle(
        RemoveSavedPlaylistCommand request,
        CancellationToken cancellationToken)
    {
        if (!_currentUser.IsAuthenticated)
        {
            return Result.Failure<RemoveSavedPlaylistCommandResult>(LibraryErrors.NotLoggedIn);
        }

        SavedPlaylist? savedPlaylist = await _unit.SavedPlaylists.GetAsync(
            UserId.From(_currentUser.Id), PlaylistId.From(request.PlaylistId), cancellationToken);
        if (savedPlaylist is not null)
        {
            await _unit.SavedPlaylists.DeleteAsync(savedPlaylist, cancellationToken);
        }

        return new RemoveSavedPlaylistCommandResult();
    }
}
