using MediatR;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using SpotifyClone.Library.Application.Abstractions;
using SpotifyClone.Library.Domain.Aggregates.FollowedArtists;
using SpotifyClone.Library.Domain.Aggregates.FollowedUsers;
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
    IFollowedUserRepository followedUsers,
    IPublisher publisher)
    : EfCoreUnitOfWorkBase<LibraryAppDbContext>(context, publisher),
    ILibraryUnitOfWork
{
    public ISavedAlbumRepository SavedAlbums => savedAlbums;
    public ISavedPlaylistRepository SavedPlaylists => savedPlaylists;
    public IFollowedArtistRepository FollowedArtists => followedArtists;
    public IFollowedUserRepository FollowedUsers => followedUsers;

    /// <summary>
    /// Two identical requests at the same moment both save the same thing, and the second one
    /// breaks the unique index. It's saved then, which is all that one wanted.
    /// </summary>
    public override async Task<int> CommitAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            return await base.CommitAsync(cancellationToken);
        }
        catch (DbUpdateException ex)
            when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            DbContext.ChangeTracker.Clear();
            return 0;
        }
    }
}
