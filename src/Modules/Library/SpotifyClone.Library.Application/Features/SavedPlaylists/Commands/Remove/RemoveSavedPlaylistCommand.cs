using SpotifyClone.Library.Application.Abstractions;

namespace SpotifyClone.Library.Application.Features.SavedPlaylists.Commands.Remove;

public sealed record RemoveSavedPlaylistCommand(
    Guid PlaylistId)
    : ILibraryPersistentCommand<RemoveSavedPlaylistCommandResult>;
