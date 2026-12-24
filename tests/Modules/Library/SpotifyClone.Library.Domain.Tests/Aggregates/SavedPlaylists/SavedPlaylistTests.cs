using FluentAssertions;
using SpotifyClone.Library.Domain.Aggregates.SavedPlaylists;
using SpotifyClone.Library.Domain.Aggregates.SavedPlaylists.ValueObjects;
using SpotifyClone.Shared.Kernel.IDs;

namespace SpotifyClone.Library.Domain.Tests.Aggregates.SavedPlaylists;

public sealed class SavedPlaylistTests
{
    [Fact]
    public void Create_Should_CreateSavedPlaylist_When_ParametersAreValid()
    {
        // Arrange
        var id = SavedPlaylistId.New();
        var userId = UserId.New();
        var playlistId = PlaylistId.From(Guid.NewGuid());

        // Act
        var savedPlaylist = SavedPlaylist.Create(id, userId, playlistId);

        // Assert
        savedPlaylist.Id.Should().Be(id);
        savedPlaylist.UserId.Should().Be(userId);
        savedPlaylist.PlaylistId.Should().Be(playlistId);
        savedPlaylist.CreatedAtUtc.Should().BeCloseTo(DateTimeOffset.UtcNow, TimeSpan.FromMinutes(1));
    }

    [Fact]
    public void Create_Should_ThrowException_When_IdIsNull()
    {
        // Act
        Action act = () => SavedPlaylist.Create(null!, UserId.New(), PlaylistId.From(Guid.NewGuid()));

        // Assert
        act.Should().Throw<ArgumentNullException>();
    }

    [Fact]
    public void Create_Should_ThrowException_When_UserIdIsNull()
    {
        // Act
        Action act = () => SavedPlaylist.Create(SavedPlaylistId.New(), null!, PlaylistId.From(Guid.NewGuid()));

        // Assert
        act.Should().Throw<ArgumentNullException>();
    }

    [Fact]
    public void Create_Should_ThrowException_When_PlaylistIdIsNull()
    {
        // Act
        Action act = () => SavedPlaylist.Create(SavedPlaylistId.New(), UserId.New(), null!);

        // Assert
        act.Should().Throw<ArgumentNullException>();
    }
}
