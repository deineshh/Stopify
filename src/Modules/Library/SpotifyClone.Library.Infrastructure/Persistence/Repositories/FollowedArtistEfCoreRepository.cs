using Microsoft.EntityFrameworkCore;
using SpotifyClone.Library.Domain.Aggregates.FollowedArtists;
using SpotifyClone.Library.Domain.Aggregates.FollowedArtists.ValueObjects;
using SpotifyClone.Library.Infrastructure.Persistence.Database;
using SpotifyClone.Shared.Kernel.IDs;

namespace SpotifyClone.Library.Infrastructure.Persistence.Repositories;

internal sealed class FollowedArtistEfCoreRepository(LibraryAppDbContext context)
    : IFollowedArtistRepository
{
    private readonly DbSet<FollowedArtist> _followedArtists = context.FollowedArtists;

    public async Task<FollowedArtist?> GetAsync(
        UserId userId,
        ArtistId artistId,
        CancellationToken cancellationToken = default)
        => await _followedArtists
            .Where(f => f.UserId == userId && f.ArtistId == artistId)
            .SingleOrDefaultAsync(cancellationToken);

    public async Task<IEnumerable<FollowedArtist>> GetAllByUserAsync(
        UserId userId,
        CancellationToken cancellationToken = default)
        => await _followedArtists
            .Where(f => f.UserId == userId)
            .ToListAsync(cancellationToken);

    public async Task AddAsync(
        FollowedArtist followedArtist,
        CancellationToken cancellationToken = default)
        => await _followedArtists.AddAsync(followedArtist, cancellationToken);

    public async Task DeleteAsync(
        FollowedArtist followedArtist,
        CancellationToken cancellationToken = default)
        => _followedArtists.Remove(followedArtist);

    public async Task DeleteAllAsync(
        IEnumerable<FollowedArtist> followedArtists,
        CancellationToken cancellationToken = default)
        => _followedArtists.RemoveRange(followedArtists);
}
