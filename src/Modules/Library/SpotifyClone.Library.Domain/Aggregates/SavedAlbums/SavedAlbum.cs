using SpotifyClone.Library.Domain.Aggregates.SavedAlbums.ValueObjects;
using SpotifyClone.Shared.BuildingBlocks.Domain.Primitives;
using SpotifyClone.Shared.Kernel.IDs;

namespace SpotifyClone.Library.Domain.Aggregates.SavedAlbums;

/// <summary>An album in a user's library. It was saved at <c>CreatedAtUtc</c>.</summary>
public sealed class SavedAlbum : AggregateRoot<SavedAlbumId, Guid>
{
    public UserId UserId { get; private set; } = null!;
    public AlbumId AlbumId { get; private set; } = null!;

    public static SavedAlbum Create(
        SavedAlbumId id,
        UserId userId,
        AlbumId albumId)
    {
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(userId);
        ArgumentNullException.ThrowIfNull(albumId);

        return new SavedAlbum(id, userId, albumId);
    }

    private SavedAlbum(
        SavedAlbumId id,
        UserId userId,
        AlbumId albumId)
        : base(id)
    {
        UserId = userId;
        AlbumId = albumId;
    }

    private SavedAlbum()
    {
    }
}
