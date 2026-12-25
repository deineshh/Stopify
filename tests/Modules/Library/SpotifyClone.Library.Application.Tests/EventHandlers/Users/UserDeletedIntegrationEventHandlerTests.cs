using Moq;
using SpotifyClone.Library.Application.Abstractions;
using SpotifyClone.Library.Application.EventHandlers.Users;
using SpotifyClone.Library.Domain.Aggregates.FollowedArtists;
using SpotifyClone.Library.Domain.Aggregates.FollowedArtists.ValueObjects;
using SpotifyClone.Library.Domain.Aggregates.FollowedUsers;
using SpotifyClone.Library.Domain.Aggregates.FollowedUsers.ValueObjects;
using SpotifyClone.Library.Domain.Aggregates.SavedAlbums;
using SpotifyClone.Library.Domain.Aggregates.SavedAlbums.ValueObjects;
using SpotifyClone.Library.Domain.Aggregates.SavedPlaylists;
using SpotifyClone.Library.Domain.Aggregates.SavedPlaylists.ValueObjects;
using SpotifyClone.Shared.IntegrationEvents.Accounts.Users;
using SpotifyClone.Shared.Kernel.IDs;

namespace SpotifyClone.Library.Application.Tests.EventHandlers.Users;

public sealed class UserDeletedIntegrationEventHandlerTests
{
    private readonly Mock<ILibraryUnitOfWork> _unit = new();
    private readonly Mock<ISavedAlbumRepository> _savedAlbums = new();
    private readonly Mock<ISavedPlaylistRepository> _savedPlaylists = new();
    private readonly Mock<IFollowedArtistRepository> _followedArtists = new();
    private readonly Mock<IFollowedUserRepository> _followedUsers = new();

    private readonly UserDeletedIntegrationEventHandler _handler;

    public UserDeletedIntegrationEventHandlerTests()
    {
        _unit.SetupGet(x => x.SavedAlbums)
            .Returns(_savedAlbums.Object);
        _unit.SetupGet(x => x.SavedPlaylists)
            .Returns(_savedPlaylists.Object);
        _unit.SetupGet(x => x.FollowedArtists)
            .Returns(_followedArtists.Object);
        _unit.SetupGet(x => x.FollowedUsers)
            .Returns(_followedUsers.Object);

        _handler = new UserDeletedIntegrationEventHandler(_unit.Object);
    }

    [Fact]
    public async Task Handle_Should_DeleteLibraryOfUser_And_Commit()
    {
        // Arrange
        var userId = UserId.New();
        List<SavedAlbum> savedAlbums =
            [SavedAlbum.Create(SavedAlbumId.New(), userId, AlbumId.From(Guid.NewGuid()))];
        List<SavedPlaylist> savedPlaylists =
            [SavedPlaylist.Create(SavedPlaylistId.New(), userId, PlaylistId.From(Guid.NewGuid()))];
        List<FollowedArtist> followedArtists =
            [FollowedArtist.Create(FollowedArtistId.New(), userId, ArtistId.From(Guid.NewGuid()))];
        List<FollowedUser> followedUsers =
            [
                FollowedUser.Create(FollowedUserId.New(), userId, UserId.New()),
                FollowedUser.Create(FollowedUserId.New(), UserId.New(), userId),
            ];

        _savedAlbums
            .Setup(x => x.GetAllByUserAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(savedAlbums);
        _savedPlaylists
            .Setup(x => x.GetAllByUserAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(savedPlaylists);
        _followedArtists
            .Setup(x => x.GetAllByUserAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(followedArtists);
        _followedUsers
            .Setup(x => x.GetAllByUserAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(followedUsers);

        // Act
        await _handler.Handle(new UserDeletedIntegrationEvent(userId.Value), CancellationToken.None);

        // Assert
        _savedAlbums.Verify(
            x => x.DeleteAllAsync(savedAlbums, It.IsAny<CancellationToken>()),
            Times.Once);
        _savedPlaylists.Verify(
            x => x.DeleteAllAsync(savedPlaylists, It.IsAny<CancellationToken>()),
            Times.Once);
        _followedArtists.Verify(
            x => x.DeleteAllAsync(followedArtists, It.IsAny<CancellationToken>()),
            Times.Once);
        _followedUsers.Verify(
            x => x.DeleteAllAsync(followedUsers, It.IsAny<CancellationToken>()),
            Times.Once);
        _unit.Verify(
            x => x.CommitAsync(It.IsAny<CancellationToken>()),
            Times.Once);
    }
}
