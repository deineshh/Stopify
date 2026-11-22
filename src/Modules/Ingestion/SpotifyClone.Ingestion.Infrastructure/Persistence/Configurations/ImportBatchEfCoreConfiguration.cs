using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SpotifyClone.Ingestion.Domain.Aggregates.ImportBatches;
using SpotifyClone.Ingestion.Infrastructure.Persistence.Configurations.Converters;

namespace SpotifyClone.Ingestion.Infrastructure.Persistence.Configurations;

internal sealed class ImportBatchEfCoreConfiguration
    : IEntityTypeConfiguration<ImportBatch>
{
    public void Configure(EntityTypeBuilder<ImportBatch> builder)
    {
        builder.ToTable("import_batches");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasColumnName("id")
            .HasConversion(IngestionEfCoreValueConverters.ImportBatchIdConverter)
            .ValueGeneratedNever();

        builder.Property(x => x.CreatedAtUtc)
            .HasColumnName("created_at_utc")
            .IsRequired();

        builder.Property(x => x.RequestedBy)
            .HasColumnName("requested_by")
            .HasConversion(IngestionEfCoreValueConverters.UserIdConverter)
            .IsRequired();
        builder.HasIndex(x => x.RequestedBy);

        builder.Property(x => x.RequestedByRole)
            .HasColumnName("requested_by_role")
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(x => x.Status)
            .HasColumnName("status")
            .HasConversion(IngestionEfCoreValueConverters.ImportBatchStatusConverter)
            .HasMaxLength(30)
            .IsRequired();

        builder.Property(x => x.PublishAnywayRequested)
            .HasColumnName("publish_anyway_requested")
            .IsRequired();

        builder.Property(x => x.CompletedAtUtc)
            .HasColumnName("completed_at_utc")
            .IsRequired(false);

        builder.HasMany(x => x.Items)
            .WithOne()
            .HasForeignKey("BatchId")
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(x => x.Items)
            .HasField("_items")
            .UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasMany(x => x.Artists)
            .WithOne()
            .HasForeignKey("BatchId")
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(x => x.Artists)
            .HasField("_artists")
            .UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasMany(x => x.Albums)
            .WithOne()
            .HasForeignKey("BatchId")
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(x => x.Albums)
            .HasField("_albums")
            .UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.Ignore(x => x.IsFinished);
        builder.Ignore(x => x.DomainEvents);
    }
}
