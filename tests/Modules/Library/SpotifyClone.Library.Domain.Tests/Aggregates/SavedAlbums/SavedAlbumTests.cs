using FluentAssertions;
using SpotifyClone.Library.Domain.Aggregates.SavedAlbums;
using SpotifyClone.Library.Domain.Aggregates.SavedAlbums.ValueObjects;
using SpotifyClone.Shared.Kernel.IDs;

namespace SpotifyClone.Library.Domain.Tests.Aggregates.SavedAlbums;

public sealed class SavedAlbumTests
{
    [Fact]
    public void Create_Should_CreateSavedAlbum_When_ParametersAreValid()
    {
        // Arrange
        var id = SavedAlbumId.New();
        var userId = UserId.New();
        var albumId = AlbumId.From(Guid.NewGuid());

        // Act
        var savedAlbum = SavedAlbum.Create(id, userId, albumId);

        // Assert
        savedAlbum.Id.Should().Be(id);
        savedAlbum.UserId.Should().Be(userId);
        savedAlbum.AlbumId.Should().Be(albumId);
        savedAlbum.CreatedAtUtc.Should().BeCloseTo(DateTimeOffset.UtcNow, TimeSpan.FromMinutes(1));
    }

    [Fact]
    public void Create_Should_ThrowException_When_IdIsNull()
    {
        // Act
        Action act = () => SavedAlbum.Create(null!, UserId.New(), AlbumId.From(Guid.NewGuid()));

        // Assert
        act.Should().Throw<ArgumentNullException>();
    }

    [Fact]
    public void Create_Should_ThrowException_When_UserIdIsNull()
    {
        // Act
        Action act = () => SavedAlbum.Create(SavedAlbumId.New(), null!, AlbumId.From(Guid.NewGuid()));

        // Assert
        act.Should().Throw<ArgumentNullException>();
    }

    [Fact]
    public void Create_Should_ThrowException_When_AlbumIdIsNull()
    {
        // Act
        Action act = () => SavedAlbum.Create(SavedAlbumId.New(), UserId.New(), null!);

        // Assert
        act.Should().Throw<ArgumentNullException>();
    }
}
