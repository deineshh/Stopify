using MediatR;
using SpotifyClone.Library.Application.Abstractions;
using SpotifyClone.Library.Domain.Aggregates.FollowedArtists;
using SpotifyClone.Library.Domain.Aggregates.SavedAlbums;
using SpotifyClone.Library.Domain.Aggregates.SavedPlaylists;
using SpotifyClone.Library.Infrastructure.Persistence.Database;
using SpotifyClone.Shared.BuildingBlocks.Infrastructure.Persistence;

namespace SpotifyClone.Library.Infrastructure.Persistence;

internal sealed class LibraryEfCoreUnitOfWork(
    LibraryAppDbContext context,
    ISavedAlbumRepository savedAlbums,
    ISavedPlaylistRepository savedPlaylists,
    IFollowedArtistRepository followedArtists,
    IPublisher publisher)
    : EfCoreUnitOfWorkBase<LibraryAppDbContext>(context, publisher),
    ILibraryUnitOfWork
{
    public ISavedAlbumRepository SavedAlbums => savedAlbums;
    public ISavedPlaylistRepository SavedPlaylists => savedPlaylists;
    public IFollowedArtistRepository FollowedArtists => followedArtists;
}
