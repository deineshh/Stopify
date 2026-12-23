using SpotifyClone.Library.Domain.Aggregates.SavedAlbums.ValueObjects;
using SpotifyClone.Shared.Kernel.IDs;

namespace SpotifyClone.Library.Domain.Aggregates.SavedAlbums;

public interface ISavedAlbumRepository
{
    Task<SavedAlbum?> GetAsync(
        UserId userId,
        AlbumId albumId,
        CancellationToken cancellationToken = default);

    Task<IEnumerable<SavedAlbum>> GetAllByUserAsync(
        UserId userId,
        CancellationToken cancellationToken = default);

    Task AddAsync(
        SavedAlbum savedAlbum,
        CancellationToken cancellationToken = default);

    Task DeleteAsync(
        SavedAlbum savedAlbum,
        CancellationToken cancellationToken = default);

    Task DeleteAllAsync(
        IEnumerable<SavedAlbum> savedAlbums,
        CancellationToken cancellationToken = default);
}
