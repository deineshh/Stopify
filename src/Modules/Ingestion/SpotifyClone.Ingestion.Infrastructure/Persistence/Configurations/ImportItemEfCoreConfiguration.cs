using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SpotifyClone.Ingestion.Domain.Aggregates.ImportBatches.Entities;
using SpotifyClone.Ingestion.Domain.Aggregates.ImportBatches.Rules;
using SpotifyClone.Ingestion.Domain.Aggregates.ImportBatches.ValueObjects;
using SpotifyClone.Ingestion.Infrastructure.Persistence.Configurations.Converters;

namespace SpotifyClone.Ingestion.Infrastructure.Persistence.Configurations;

internal sealed class ImportItemEfCoreConfiguration
    : IEntityTypeConfiguration<ImportItem>
{
    public void Configure(EntityTypeBuilder<ImportItem> builder)
    {
        builder.ToTable("import_items");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasColumnName("id")
            .HasConversion(IngestionEfCoreValueConverters.ImportItemIdConverter)
            .ValueGeneratedNever();

        builder.Property<ImportBatchId>("BatchId")
            .HasColumnName("batch_id")
            .HasConversion(IngestionEfCoreValueConverters.ImportBatchIdConverter)
            .IsRequired();

        builder.Property(x => x.Position)
            .HasColumnName("position")
            .IsRequired();

        builder.OwnsOne(x => x.Source, sourceBuilder =>
        {
            sourceBuilder.Property(x => x.Provider)
                .HasColumnName("source_provider")
                .HasMaxLength(20)
                .IsRequired();

            sourceBuilder.Property(x => x.ExternalId)
                .HasColumnName("source_external_id")
                .HasMaxLength(ImportSource.MaxExternalIdLength)
                .IsRequired();

            sourceBuilder.HasIndex(x => new { x.Provider, x.ExternalId });
        });
        builder.Navigation(x => x.Source).IsRequired();

        builder.Property(x => x.Title)
            .HasColumnName("title")
            .HasMaxLength(ImportBatchRules.TrackTitleMaxLength)
            .IsRequired();

        builder.Property(x => x.MainArtistKeys)
            .HasColumnName("main_artist_keys")
            .IsRequired();

        builder.Property(x => x.FeaturedArtistKeys)
            .HasColumnName("featured_artist_keys")
            .IsRequired();

        builder.Property(x => x.AlbumKey)
            .HasColumnName("album_key")
            .HasMaxLength(ResolutionKey.MaxLength)
            .IsRequired();

        builder.Property(x => x.IsExplicit)
            .HasColumnName("is_explicit")
            .IsRequired();

        builder.Property(x => x.GenreIds)
            .HasColumnName("genre_ids")
            .IsRequired();

        builder.Property(x => x.MoodIds)
            .HasColumnName("mood_ids")
            .IsRequired();

        builder.Property(x => x.Status)
            .HasColumnName("status")
            .HasConversion(IngestionEfCoreValueConverters.ImportItemStatusConverter)
            .HasMaxLength(30)
            .IsRequired();

        builder.Property(x => x.FailureStage)
            .HasColumnName("failure_stage")
            .HasConversion(IngestionEfCoreValueConverters.ImportFailureStageNullableConverter)
            .HasMaxLength(30)
            .IsRequired(false);

        builder.Property(x => x.FailureReason)
            .HasColumnName("failure_reason")
            .HasMaxLength(ImportBatchRules.FailureReasonMaxLength)
            .IsRequired(false);

        builder.Property(x => x.FailureErrors)
            .HasColumnName("failure_errors")
            .HasColumnType("jsonb")
            .HasConversion(
                IngestionEfCoreValueConverters.ImportFailureErrorsConverter,
                IngestionEfCoreValueConverters.ImportFailureErrorsComparer)
            .IsRequired();

        builder.Property(x => x.Attempts)
            .HasColumnName("attempts")
            .IsRequired();

        builder.Property(x => x.LocalFilePath)
            .HasColumnName("local_file_path")
            .IsRequired(false);

        builder.Property(x => x.TrackId)
            .HasColumnName("track_id")
            .IsRequired(false);
        builder.HasIndex(x => x.TrackId);

        builder.Property(x => x.AudioAssetId)
            .HasColumnName("audio_asset_id")
            .IsRequired(false);
        builder.HasIndex(x => x.AudioAssetId);

        builder.Property(x => x.StatusChangedAt)
            .HasColumnName("status_changed_at")
            .IsRequired();

        builder.Ignore(x => x.IsActive);
    }
}
