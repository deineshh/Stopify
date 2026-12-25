using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SpotifyClone.Catalog.Domain.Aggregates.Lyrics;
using SpotifyClone.Catalog.Domain.Aggregates.Tracks;
using SpotifyClone.Catalog.Infrastructure.Persistence.Configurations.Converters;

namespace SpotifyClone.Catalog.Infrastructure.Persistence.Configurations;

internal sealed class LyricsSearchEfCoreConfiguration : IEntityTypeConfiguration<LyricsSearch>
{
    public void Configure(EntityTypeBuilder<LyricsSearch> builder)
    {
        builder.ToTable("lyrics_searches");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasColumnName("track_id")
            .HasConversion(CatalogEfCoreValueConverters.TrackIdConverter)
            .ValueGeneratedNever();

        builder.HasOne<Track>()
            .WithOne()
            .HasForeignKey<LyricsSearch>(x => x.Id)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Property(x => x.CreatedAtUtc)
            .HasColumnName("created_at_utc")
            .IsRequired();

        builder.Property(x => x.Attempts)
            .HasColumnName("attempts")
            .IsRequired();

        builder.Property(x => x.NextAttemptAt)
            .HasColumnName("next_attempt_at_utc");

        builder.Ignore(x => x.DomainEvents);
    }
}
