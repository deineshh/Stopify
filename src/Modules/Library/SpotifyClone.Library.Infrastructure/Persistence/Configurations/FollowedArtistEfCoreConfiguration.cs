using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SpotifyClone.Library.Domain.Aggregates.FollowedArtists;
using SpotifyClone.Library.Infrastructure.Persistence.Configurations.Converters;

namespace SpotifyClone.Library.Infrastructure.Persistence.Configurations;

internal sealed class FollowedArtistEfCoreConfiguration
    : IEntityTypeConfiguration<FollowedArtist>
{
    public void Configure(EntityTypeBuilder<FollowedArtist> builder)
    {
        builder.ToTable("followed_artists");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasColumnName("id")
            .HasConversion(LibraryEfCoreValueConverters.FollowedArtistIdConverter)
            .ValueGeneratedNever();

        builder.Property(x => x.CreatedAtUtc)
            .HasColumnName("created_at_utc")
            .IsRequired();

        builder.Property(x => x.UserId)
            .HasColumnName("user_id")
            .HasConversion(LibraryEfCoreValueConverters.UserIdConverter)
            .IsRequired();

        builder.Property(x => x.ArtistId)
            .HasColumnName("artist_id")
            .HasConversion(LibraryEfCoreValueConverters.ArtistIdConverter)
            .IsRequired();

        builder.HasIndex(x => new { x.UserId, x.ArtistId })
            .IsUnique();

        builder.Ignore(x => x.DomainEvents);
    }
}
