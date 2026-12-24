using Microsoft.EntityFrameworkCore;
using SpotifyClone.Library.Domain.Aggregates.SavedPlaylists;
using SpotifyClone.Library.Domain.Aggregates.SavedPlaylists.ValueObjects;
using SpotifyClone.Library.Infrastructure.Persistence.Database;
using SpotifyClone.Shared.Kernel.IDs;

namespace SpotifyClone.Library.Infrastructure.Persistence.Repositories;

internal sealed class SavedPlaylistEfCoreRepository(LibraryAppDbContext context)
    : ISavedPlaylistRepository
{
    private readonly DbSet<SavedPlaylist> _savedPlaylists = context.SavedPlaylists;

    public async Task<SavedPlaylist?> GetAsync(
        UserId userId,
        PlaylistId playlistId,
        CancellationToken cancellationToken = default)
        => await _savedPlaylists
            .Where(s => s.UserId == userId && s.PlaylistId == playlistId)
            .SingleOrDefaultAsync(cancellationToken);

    public async Task<IEnumerable<SavedPlaylist>> GetAllByUserAsync(
        UserId userId,
        CancellationToken cancellationToken = default)
        => await _savedPlaylists
            .Where(s => s.UserId == userId)
            .ToListAsync(cancellationToken);

    public async Task AddAsync(
        SavedPlaylist savedPlaylist,
        CancellationToken cancellationToken = default)
        => await _savedPlaylists.AddAsync(savedPlaylist, cancellationToken);

    public async Task DeleteAsync(
        SavedPlaylist savedPlaylist,
        CancellationToken cancellationToken = default)
        => _savedPlaylists.Remove(savedPlaylist);

    public async Task DeleteAllAsync(
        IEnumerable<SavedPlaylist> savedPlaylists,
        CancellationToken cancellationToken = default)
        => _savedPlaylists.RemoveRange(savedPlaylists);
}
