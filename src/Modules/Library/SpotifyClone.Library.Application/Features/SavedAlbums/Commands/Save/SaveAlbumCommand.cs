using SpotifyClone.Library.Application.Abstractions;

namespace SpotifyClone.Library.Application.Features.SavedAlbums.Commands.Save;

public sealed record SaveAlbumCommand(
    Guid AlbumId)
    : ILibraryPersistentCommand<SaveAlbumCommandResult>;
