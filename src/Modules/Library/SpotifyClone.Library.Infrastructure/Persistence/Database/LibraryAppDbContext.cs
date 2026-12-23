using Microsoft.EntityFrameworkCore;
using SpotifyClone.Library.Domain.Aggregates.FollowedArtists;
using SpotifyClone.Library.Domain.Aggregates.SavedAlbums;
using SpotifyClone.Shared.BuildingBlocks.Infrastructure.Persistence.Database;

namespace SpotifyClone.Library.Infrastructure.Persistence.Database;

public sealed class LibraryAppDbContext(DbContextOptions<LibraryAppDbContext> options)
    : ApplicationDbContext<LibraryAppDbContext>("library", options)
{
    public DbSet<SavedAlbum> SavedAlbums => Set<SavedAlbum>();
    public DbSet<FollowedArtist> FollowedArtists => Set<FollowedArtist>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.ApplyConfigurationsFromAssembly(typeof(LibraryAppDbContext).Assembly);
    }
}
