using Microsoft.EntityFrameworkCore;
using SpotifyClone.Library.Domain.Aggregates.SavedAlbums;
using SpotifyClone.Library.Domain.Aggregates.SavedAlbums.ValueObjects;
using SpotifyClone.Library.Infrastructure.Persistence.Database;
using SpotifyClone.Shared.Kernel.IDs;

namespace SpotifyClone.Library.Infrastructure.Persistence.Repositories;

internal sealed class SavedAlbumEfCoreRepository(LibraryAppDbContext context)
    : ISavedAlbumRepository
{
    private readonly DbSet<SavedAlbum> _savedAlbums = context.SavedAlbums;

    public async Task<SavedAlbum?> GetAsync(
        UserId userId,
        AlbumId albumId,
        CancellationToken cancellationToken = default)
        => await _savedAlbums
            .Where(s => s.UserId == userId && s.AlbumId == albumId)
            .SingleOrDefaultAsync(cancellationToken);

    public async Task<IEnumerable<SavedAlbum>> GetAllByUserAsync(
        UserId userId,
        CancellationToken cancellationToken = default)
        => await _savedAlbums
            .Where(s => s.UserId == userId)
            .ToListAsync(cancellationToken);

    public async Task AddAsync(
        SavedAlbum savedAlbum,
        CancellationToken cancellationToken = default)
        => await _savedAlbums.AddAsync(savedAlbum, cancellationToken);

    public async Task DeleteAsync(
        SavedAlbum savedAlbum,
        CancellationToken cancellationToken = default)
        => _savedAlbums.Remove(savedAlbum);

    public async Task DeleteAllAsync(
        IEnumerable<SavedAlbum> savedAlbums,
        CancellationToken cancellationToken = default)
        => _savedAlbums.RemoveRange(savedAlbums);
}
