using Microsoft.EntityFrameworkCore;
using SpotifyClone.Library.Domain.Aggregates.FollowedArtists;
using SpotifyClone.Library.Domain.Aggregates.FollowedUsers;
using SpotifyClone.Library.Domain.Aggregates.SavedAlbums;
using SpotifyClone.Library.Domain.Aggregates.SavedPlaylists;
using SpotifyClone.Shared.BuildingBlocks.Infrastructure.Persistence.Database;

namespace SpotifyClone.Library.Infrastructure.Persistence.Database;

public sealed class LibraryAppDbContext(DbContextOptions<LibraryAppDbContext> options)
    : ApplicationDbContext<LibraryAppDbContext>("library", options)
{
    public DbSet<SavedAlbum> SavedAlbums => Set<SavedAlbum>();
    public DbSet<SavedPlaylist> SavedPlaylists => Set<SavedPlaylist>();
    public DbSet<FollowedArtist> FollowedArtists => Set<FollowedArtist>();
    public DbSet<FollowedUser> FollowedUsers => Set<FollowedUser>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.ApplyConfigurationsFromAssembly(typeof(LibraryAppDbContext).Assembly);
    }
}
