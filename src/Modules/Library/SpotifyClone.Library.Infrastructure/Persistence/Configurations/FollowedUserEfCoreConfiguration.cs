using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SpotifyClone.Library.Domain.Aggregates.FollowedUsers;
using SpotifyClone.Library.Infrastructure.Persistence.Configurations.Converters;

namespace SpotifyClone.Library.Infrastructure.Persistence.Configurations;

internal sealed class FollowedUserEfCoreConfiguration
    : IEntityTypeConfiguration<FollowedUser>
{
    public void Configure(EntityTypeBuilder<FollowedUser> builder)
    {
        builder.ToTable("followed_users");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasColumnName("id")
            .HasConversion(LibraryEfCoreValueConverters.FollowedUserIdConverter)
            .ValueGeneratedNever();

        builder.Property(x => x.CreatedAtUtc)
            .HasColumnName("created_at_utc")
            .IsRequired();

        builder.Property(x => x.UserId)
            .HasColumnName("user_id")
            .HasConversion(LibraryEfCoreValueConverters.UserIdConverter)
            .IsRequired();

        builder.Property(x => x.TargetUserId)
            .HasColumnName("target_user_id")
            .HasConversion(LibraryEfCoreValueConverters.UserIdConverter)
            .IsRequired();

        builder.HasIndex(x => new { x.UserId, x.TargetUserId })
            .IsUnique();

        // Who follows a user.
        builder.HasIndex(x => x.TargetUserId);

        builder.Ignore(x => x.DomainEvents);
    }
}
