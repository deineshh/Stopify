using SpotifyClone.Library.Domain.Aggregates.FollowedArtists;
using SpotifyClone.Library.Domain.Aggregates.SavedAlbums;
using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions;

namespace SpotifyClone.Library.Application.Abstractions;

public interface ILibraryUnitOfWork : IUnitOfWork
{
    ISavedAlbumRepository SavedAlbums { get; }
    IFollowedArtistRepository FollowedArtists { get; }
}
