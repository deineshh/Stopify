using SpotifyClone.Library.Application.Abstractions;

namespace SpotifyClone.Library.Application.Features.SavedPlaylists.Commands.Save;

public sealed record SavePlaylistCommand(
    Guid PlaylistId)
    : ILibraryPersistentCommand<SavePlaylistCommandResult>;
