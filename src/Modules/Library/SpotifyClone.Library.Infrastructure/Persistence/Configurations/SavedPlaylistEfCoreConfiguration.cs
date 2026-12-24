using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SpotifyClone.Library.Domain.Aggregates.SavedPlaylists;
using SpotifyClone.Library.Infrastructure.Persistence.Configurations.Converters;

namespace SpotifyClone.Library.Infrastructure.Persistence.Configurations;

internal sealed class SavedPlaylistEfCoreConfiguration
    : IEntityTypeConfiguration<SavedPlaylist>
{
    public void Configure(EntityTypeBuilder<SavedPlaylist> builder)
    {
        builder.ToTable("saved_playlists");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasColumnName("id")
            .HasConversion(LibraryEfCoreValueConverters.SavedPlaylistIdConverter)
            .ValueGeneratedNever();

        builder.Property(x => x.CreatedAtUtc)
            .HasColumnName("created_at_utc")
            .IsRequired();

        builder.Property(x => x.UserId)
            .HasColumnName("user_id")
            .HasConversion(LibraryEfCoreValueConverters.UserIdConverter)
            .IsRequired();

        builder.Property(x => x.PlaylistId)
            .HasColumnName("playlist_id")
            .HasConversion(LibraryEfCoreValueConverters.PlaylistIdConverter)
            .IsRequired();

        builder.HasIndex(x => new { x.UserId, x.PlaylistId })
            .IsUnique();

        builder.Ignore(x => x.DomainEvents);
    }
}
