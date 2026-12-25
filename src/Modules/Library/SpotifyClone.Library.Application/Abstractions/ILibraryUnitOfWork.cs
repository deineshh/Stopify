using SpotifyClone.Library.Domain.Aggregates.FollowedArtists;
using SpotifyClone.Library.Domain.Aggregates.FollowedUsers;
using SpotifyClone.Library.Domain.Aggregates.SavedAlbums;
using SpotifyClone.Library.Domain.Aggregates.SavedPlaylists;
using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions;

namespace SpotifyClone.Library.Application.Abstractions;

public interface ILibraryUnitOfWork : IUnitOfWork
{
    ISavedAlbumRepository SavedAlbums { get; }
    ISavedPlaylistRepository SavedPlaylists { get; }
    IFollowedArtistRepository FollowedArtists { get; }
    IFollowedUserRepository FollowedUsers { get; }
}
