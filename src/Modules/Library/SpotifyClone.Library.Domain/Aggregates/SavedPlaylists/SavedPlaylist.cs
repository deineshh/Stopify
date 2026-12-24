using SpotifyClone.Library.Domain.Aggregates.SavedPlaylists.ValueObjects;
using SpotifyClone.Shared.BuildingBlocks.Domain.Primitives;
using SpotifyClone.Shared.Kernel.IDs;

namespace SpotifyClone.Library.Domain.Aggregates.SavedPlaylists;

/// <summary>A playlist in a user's library. It was saved at <c>CreatedAtUtc</c>.</summary>
public sealed class SavedPlaylist : AggregateRoot<SavedPlaylistId, Guid>
{
    public UserId UserId { get; private set; } = null!;
    public PlaylistId PlaylistId { get; private set; } = null!;

    public static SavedPlaylist Create(
        SavedPlaylistId id,
        UserId userId,
        PlaylistId playlistId)
    {
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(userId);
        ArgumentNullException.ThrowIfNull(playlistId);

        return new SavedPlaylist(id, userId, playlistId);
    }

    private SavedPlaylist(
        SavedPlaylistId id,
        UserId userId,
        PlaylistId playlistId)
        : base(id)
    {
        UserId = userId;
        PlaylistId = playlistId;
    }

    private SavedPlaylist()
    {
    }
}
