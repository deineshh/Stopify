using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SpotifyClone.Ingestion.Domain.Aggregates.ImportBatches.Entities;
using SpotifyClone.Ingestion.Domain.Aggregates.ImportBatches.Rules;
using SpotifyClone.Ingestion.Domain.Aggregates.ImportBatches.ValueObjects;
using SpotifyClone.Ingestion.Infrastructure.Persistence.Configurations.Converters;

namespace SpotifyClone.Ingestion.Infrastructure.Persistence.Configurations;

internal sealed class ArtistResolutionEfCoreConfiguration
    : IEntityTypeConfiguration<ArtistResolution>
{
    public void Configure(EntityTypeBuilder<ArtistResolution> builder)
    {
        builder.ToTable("import_artist_resolutions");

        builder.Property<ImportBatchId>("BatchId")
            .HasColumnName("batch_id")
            .HasConversion(IngestionEfCoreValueConverters.ImportBatchIdConverter)
            .IsRequired();

        builder.Property(x => x.Id)
            .HasColumnName("key")
            .HasConversion(IngestionEfCoreValueConverters.ResolutionKeyConverter)
            .HasMaxLength(ResolutionKey.MaxLength)
            .ValueGeneratedNever();

        // The same artist name appears in many batches, so the key is unique per batch only.
        builder.HasKey("BatchId", nameof(ArtistResolution.Id));

        builder.Property(x => x.DisplayName)
            .HasColumnName("display_name")
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(x => x.ExistingArtistId)
            .HasColumnName("existing_artist_id")
            .IsRequired(false);

        builder.Property(x => x.NewName)
            .HasColumnName("new_name")
            .HasMaxLength(ImportBatchRules.ArtistNameMaxLength)
            .IsRequired(false);

        builder.Property(x => x.CreatedArtistId)
            .HasColumnName("created_artist_id")
            .IsRequired(false);

        builder.Ignore(x => x.ArtistId);
        builder.Ignore(x => x.NeedsCreation);
    }
}
