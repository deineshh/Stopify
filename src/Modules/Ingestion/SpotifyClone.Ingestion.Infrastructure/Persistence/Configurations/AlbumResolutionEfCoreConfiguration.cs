using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SpotifyClone.Ingestion.Domain.Aggregates.ImportBatches.Entities;
using SpotifyClone.Ingestion.Domain.Aggregates.ImportBatches.Rules;
using SpotifyClone.Ingestion.Domain.Aggregates.ImportBatches.ValueObjects;
using SpotifyClone.Ingestion.Infrastructure.Persistence.Configurations.Converters;

namespace SpotifyClone.Ingestion.Infrastructure.Persistence.Configurations;

internal sealed class AlbumResolutionEfCoreConfiguration
    : IEntityTypeConfiguration<AlbumResolution>
{
    public void Configure(EntityTypeBuilder<AlbumResolution> builder)
    {
        builder.ToTable("import_album_resolutions");

        builder.Property<ImportBatchId>("BatchId")
            .HasColumnName("batch_id")
            .HasConversion(IngestionEfCoreValueConverters.ImportBatchIdConverter)
            .IsRequired();

        builder.Property(x => x.Id)
            .HasColumnName("key")
            .HasConversion(IngestionEfCoreValueConverters.ResolutionKeyConverter)
            .HasMaxLength(ResolutionKey.MaxLength)
            .ValueGeneratedNever();

        builder.HasKey("BatchId", nameof(AlbumResolution.Id));

        builder.Property(x => x.DisplayName)
            .HasColumnName("display_name")
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(x => x.ExistingAlbumId)
            .HasColumnName("existing_album_id")
            .IsRequired(false);

        builder.Property(x => x.NewTitle)
            .HasColumnName("new_title")
            .HasMaxLength(ImportBatchRules.AlbumTitleMaxLength)
            .IsRequired(false);

        builder.Property(x => x.NewMainArtistKeys)
            .HasColumnName("new_main_artist_keys")
            .IsRequired();

        builder.Property(x => x.WasPublished)
            .HasColumnName("was_published")
            .IsRequired();

        builder.Property(x => x.NeedsCover)
            .HasColumnName("needs_cover")
            .IsRequired();

        builder.Property(x => x.CoverSourceUrl)
            .HasColumnName("cover_source_url")
            .HasMaxLength(2048)
            .IsRequired(false);

        builder.Property(x => x.CoverImageId)
            .HasColumnName("cover_image_id")
            .IsRequired(false);

        builder.Property(x => x.IsCoverLinked)
            .HasColumnName("is_cover_linked")
            .IsRequired();

        builder.Property(x => x.IsUnpublished)
            .HasColumnName("is_unpublished")
            .IsRequired();

        builder.Property(x => x.CreatedAlbumId)
            .HasColumnName("created_album_id")
            .IsRequired(false);

        builder.Property(x => x.Status)
            .HasColumnName("status")
            .HasConversion(IngestionEfCoreValueConverters.AlbumImportStatusConverter)
            .HasMaxLength(30)
            .IsRequired();

        builder.Property(x => x.PublishErrors)
            .HasColumnName("publish_errors")
            .HasColumnType("jsonb")
            .HasConversion(
                IngestionEfCoreValueConverters.ImportFailureErrorsConverter,
                IngestionEfCoreValueConverters.ImportFailureErrorsComparer)
            .IsRequired();

        builder.Ignore(x => x.AlbumId);
        builder.Ignore(x => x.NeedsCreation);
        builder.Ignore(x => x.IsPrepared);
        builder.Ignore(x => x.IsDecided);
    }
}
