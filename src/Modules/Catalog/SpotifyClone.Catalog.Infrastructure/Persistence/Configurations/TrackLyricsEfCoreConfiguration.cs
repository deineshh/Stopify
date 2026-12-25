using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SpotifyClone.Catalog.Domain.Aggregates.Lyrics;
using SpotifyClone.Catalog.Domain.Aggregates.Tracks;
using SpotifyClone.Catalog.Infrastructure.Persistence.Configurations.Converters;

namespace SpotifyClone.Catalog.Infrastructure.Persistence.Configurations;

internal sealed class TrackLyricsEfCoreConfiguration : IEntityTypeConfiguration<TrackLyrics>
{
    public void Configure(EntityTypeBuilder<TrackLyrics> builder)
    {
        builder.ToTable("track_lyrics");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasColumnName("track_id")
            .HasConversion(CatalogEfCoreValueConverters.TrackIdConverter)
            .ValueGeneratedNever();

        builder.HasOne<Track>()
            .WithOne()
            .HasForeignKey<TrackLyrics>(x => x.Id)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Property(x => x.CreatedAtUtc)
            .HasColumnName("created_at_utc")
            .IsRequired();

        builder.Property(x => x.Lines)
            .HasColumnName("lines")
            .HasColumnType("jsonb")
            .HasConversion(
                CatalogEfCoreValueConverters.LyricsLinesConverter,
                CatalogEfCoreValueConverters.LyricsLinesComparer)
            .IsRequired();

        builder.Property(x => x.Provider)
            .HasColumnName("provider")
            .HasMaxLength(TrackLyrics.MaxProviderLength);

        builder.Ignore(x => x.IsSynced);
        builder.Ignore(x => x.DomainEvents);
    }
}
