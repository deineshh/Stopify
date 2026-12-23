using SpotifyClone.Library.Application.Abstractions;

namespace SpotifyClone.Library.Application.Features.SavedAlbums.Commands.Remove;

public sealed record RemoveSavedAlbumCommand(
    Guid AlbumId)
    : ILibraryPersistentCommand<RemoveSavedAlbumCommandResult>;
