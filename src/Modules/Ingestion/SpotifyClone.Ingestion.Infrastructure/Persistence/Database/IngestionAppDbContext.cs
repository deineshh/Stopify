using Microsoft.EntityFrameworkCore;
using SpotifyClone.Ingestion.Domain.Aggregates.ImportBatches;
using SpotifyClone.Ingestion.Domain.Aggregates.ImportBatches.Entities;
using SpotifyClone.Shared.BuildingBlocks.Infrastructure.Persistence.Database;

namespace SpotifyClone.Ingestion.Infrastructure.Persistence.Database;

public sealed class IngestionAppDbContext(DbContextOptions<IngestionAppDbContext> options)
    : ApplicationDbContext<IngestionAppDbContext>("ingestion", options)
{
    public DbSet<ImportBatch> ImportBatches => Set<ImportBatch>();
    public DbSet<ImportItem> ImportItems => Set<ImportItem>();
    public DbSet<ArtistResolution> ArtistResolutions => Set<ArtistResolution>();
    public DbSet<AlbumResolution> AlbumResolutions => Set<AlbumResolution>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.ApplyConfigurationsFromAssembly(typeof(IngestionAppDbContext).Assembly);
    }
}
