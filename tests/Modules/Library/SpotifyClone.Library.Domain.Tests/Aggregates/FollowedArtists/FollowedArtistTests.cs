using FluentAssertions;
using SpotifyClone.Library.Domain.Aggregates.FollowedArtists;
using SpotifyClone.Library.Domain.Aggregates.FollowedArtists.ValueObjects;
using SpotifyClone.Shared.Kernel.IDs;

namespace SpotifyClone.Library.Domain.Tests.Aggregates.FollowedArtists;

public sealed class FollowedArtistTests
{
    [Fact]
    public void Create_Should_CreateFollowedArtist_When_ParametersAreValid()
    {
        // Arrange
        var id = FollowedArtistId.New();
        var userId = UserId.New();
        var artistId = ArtistId.From(Guid.NewGuid());

        // Act
        var followedArtist = FollowedArtist.Create(id, userId, artistId);

        // Assert
        followedArtist.Id.Should().Be(id);
        followedArtist.UserId.Should().Be(userId);
        followedArtist.ArtistId.Should().Be(artistId);
        followedArtist.CreatedAtUtc.Should().BeCloseTo(DateTimeOffset.UtcNow, TimeSpan.FromMinutes(1));
    }

    [Fact]
    public void Create_Should_ThrowException_When_IdIsNull()
    {
        // Act
        Action act = () => FollowedArtist.Create(null!, UserId.New(), ArtistId.From(Guid.NewGuid()));

        // Assert
        act.Should().Throw<ArgumentNullException>();
    }

    [Fact]
    public void Create_Should_ThrowException_When_UserIdIsNull()
    {
        // Act
        Action act = () => FollowedArtist.Create(FollowedArtistId.New(), null!, ArtistId.From(Guid.NewGuid()));

        // Assert
        act.Should().Throw<ArgumentNullException>();
    }

    [Fact]
    public void Create_Should_ThrowException_When_ArtistIdIsNull()
    {
        // Act
        Action act = () => FollowedArtist.Create(FollowedArtistId.New(), UserId.New(), null!);

        // Assert
        act.Should().Throw<ArgumentNullException>();
    }
}
