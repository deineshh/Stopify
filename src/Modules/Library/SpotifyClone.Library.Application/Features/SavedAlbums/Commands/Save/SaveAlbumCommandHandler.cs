using SpotifyClone.Library.Application.Abstractions;
using SpotifyClone.Library.Application.Errors;
using SpotifyClone.Library.Domain.Aggregates.SavedAlbums;
using SpotifyClone.Library.Domain.Aggregates.SavedAlbums.ValueObjects;
using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Commands;
using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Primitives;
using SpotifyClone.Shared.BuildingBlocks.Application.Results;
using SpotifyClone.Shared.Kernel.IDs;

namespace SpotifyClone.Library.Application.Features.SavedAlbums.Commands.Save;

/// <summary>Saving an album that is already saved succeeds and keeps its original date.</summary>
internal sealed class SaveAlbumCommandHandler(
    ILibraryUnitOfWork unit,
    ICurrentUser currentUser)
    : ICommandHandler<SaveAlbumCommand, SaveAlbumCommandResult>
{
    private readonly ILibraryUnitOfWork _unit = unit;
    private readonly ICurrentUser _currentUser = currentUser;

    public async Task<Result<SaveAlbumCommandResult>> Handle(
        SaveAlbumCommand request,
        CancellationToken cancellationToken)
    {
        if (!_currentUser.IsAuthenticated)
        {
            return Result.Failure<SaveAlbumCommandResult>(LibraryErrors.NotLoggedIn);
        }

        var userId = UserId.From(_currentUser.Id);
        var albumId = AlbumId.From(request.AlbumId);

        SavedAlbum? savedAlbum = await _unit.SavedAlbums.GetAsync(
            userId, albumId, cancellationToken);
        if (savedAlbum is null)
        {
            await _unit.SavedAlbums.AddAsync(
                SavedAlbum.Create(SavedAlbumId.New(), userId, albumId),
                cancellationToken);
        }

        return new SaveAlbumCommandResult();
    }
}
