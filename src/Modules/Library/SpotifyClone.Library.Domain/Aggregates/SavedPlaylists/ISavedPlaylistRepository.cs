using SpotifyClone.Library.Domain.Aggregates.SavedPlaylists.ValueObjects;
using SpotifyClone.Shared.Kernel.IDs;

namespace SpotifyClone.Library.Domain.Aggregates.SavedPlaylists;

public interface ISavedPlaylistRepository
{
    Task<SavedPlaylist?> GetAsync(
        UserId userId,
        PlaylistId playlistId,
        CancellationToken cancellationToken = default);

    Task<IEnumerable<SavedPlaylist>> GetAllByUserAsync(
        UserId userId,
        CancellationToken cancellationToken = default);

    Task AddAsync(
        SavedPlaylist savedPlaylist,
        CancellationToken cancellationToken = default);

    Task DeleteAsync(
        SavedPlaylist savedPlaylist,
        CancellationToken cancellationToken = default);

    Task DeleteAllAsync(
        IEnumerable<SavedPlaylist> savedPlaylists,
        CancellationToken cancellationToken = default);
}
