using SpotifyClone.Library.Domain.Aggregates.FollowedArtists.ValueObjects;
using SpotifyClone.Shared.BuildingBlocks.Domain.Primitives;
using SpotifyClone.Shared.Kernel.IDs;

namespace SpotifyClone.Library.Domain.Aggregates.FollowedArtists;

/// <summary>An artist a user follows, since <c>CreatedAtUtc</c>.</summary>
public sealed class FollowedArtist : AggregateRoot<FollowedArtistId, Guid>
{
    public UserId UserId { get; private set; } = null!;
    public ArtistId ArtistId { get; private set; } = null!;

    public static FollowedArtist Create(
        FollowedArtistId id,
        UserId userId,
        ArtistId artistId)
    {
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(userId);
        ArgumentNullException.ThrowIfNull(artistId);

        return new FollowedArtist(id, userId, artistId);
    }

    private FollowedArtist(
        FollowedArtistId id,
        UserId userId,
        ArtistId artistId)
        : base(id)
    {
        UserId = userId;
        ArtistId = artistId;
    }

    private FollowedArtist()
    {
    }
}
