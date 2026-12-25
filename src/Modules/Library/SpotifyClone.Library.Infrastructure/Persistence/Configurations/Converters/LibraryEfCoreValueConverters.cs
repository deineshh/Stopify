using SpotifyClone.Library.Domain.Aggregates.FollowedArtists.ValueObjects;
using SpotifyClone.Library.Domain.Aggregates.FollowedUsers.ValueObjects;
using SpotifyClone.Library.Domain.Aggregates.SavedAlbums.ValueObjects;
using SpotifyClone.Library.Domain.Aggregates.SavedPlaylists.ValueObjects;
using SpotifyClone.Shared.BuildingBlocks.Infrastructure.Persistence.Converters;
using SpotifyClone.Shared.Kernel.IDs;

namespace SpotifyClone.Library.Infrastructure.Persistence.Configurations.Converters;

internal static class LibraryEfCoreValueConverters
{
    public static readonly StronglyTypedIdEfCoreConverter<SavedAlbumId, Guid> SavedAlbumIdConverter = new(
        v => SavedAlbumId.From(v));

    public static readonly StronglyTypedIdEfCoreConverter<AlbumId, Guid> AlbumIdConverter = new(
        v => AlbumId.From(v));

    public static readonly StronglyTypedIdEfCoreConverter<SavedPlaylistId, Guid> SavedPlaylistIdConverter = new(
        v => SavedPlaylistId.From(v));

    public static readonly StronglyTypedIdEfCoreConverter<PlaylistId, Guid> PlaylistIdConverter = new(
        v => PlaylistId.From(v));

    public static readonly StronglyTypedIdEfCoreConverter<FollowedArtistId, Guid> FollowedArtistIdConverter = new(
        v => FollowedArtistId.From(v));

    public static readonly StronglyTypedIdEfCoreConverter<ArtistId, Guid> ArtistIdConverter = new(
        v => ArtistId.From(v));

    public static readonly StronglyTypedIdEfCoreConverter<FollowedUserId, Guid> FollowedUserIdConverter = new(
        v => FollowedUserId.From(v));

    public static readonly StronglyTypedIdEfCoreConverter<UserId, Guid> UserIdConverter = new(
        v => UserId.From(v));
}
