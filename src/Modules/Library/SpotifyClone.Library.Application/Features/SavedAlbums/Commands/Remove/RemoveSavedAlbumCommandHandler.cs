using SpotifyClone.Library.Application.Abstractions;
using SpotifyClone.Library.Application.Errors;
using SpotifyClone.Library.Domain.Aggregates.SavedAlbums;
using SpotifyClone.Library.Domain.Aggregates.SavedAlbums.ValueObjects;
using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Commands;
using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Primitives;
using SpotifyClone.Shared.BuildingBlocks.Application.Results;
using SpotifyClone.Shared.Kernel.IDs;

namespace SpotifyClone.Library.Application.Features.SavedAlbums.Commands.Remove;

/// <summary>Removing an album that isn't saved succeeds: either way it's not in the library.</summary>
internal sealed class RemoveSavedAlbumCommandHandler(
    ILibraryUnitOfWork unit,
    ICurrentUser currentUser)
    : ICommandHandler<RemoveSavedAlbumCommand, RemoveSavedAlbumCommandResult>
{
    private readonly ILibraryUnitOfWork _unit = unit;
    private readonly ICurrentUser _currentUser = currentUser;

    public async Task<Result<RemoveSavedAlbumCommandResult>> Handle(
        RemoveSavedAlbumCommand request,
        CancellationToken cancellationToken)
    {
        if (!_currentUser.IsAuthenticated)
        {
            return Result.Failure<RemoveSavedAlbumCommandResult>(LibraryErrors.NotLoggedIn);
        }

        SavedAlbum? savedAlbum = await _unit.SavedAlbums.GetAsync(
            UserId.From(_currentUser.Id), AlbumId.From(request.AlbumId), cancellationToken);
        if (savedAlbum is not null)
        {
            await _unit.SavedAlbums.DeleteAsync(savedAlbum, cancellationToken);
        }

        return new RemoveSavedAlbumCommandResult();
    }
}
