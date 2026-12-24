using FluentAssertions;
using SpotifyClone.Streaming.Domain.Exceptions;
using SpotifyClone.Streaming.Domain.ValueObjects;

namespace SpotifyClone.Streaming.Domain.Tests.ValueObjects;

public sealed class PlaybackContextTests
{
    [Theory]
    [InlineData("album", PlaybackContext.AlbumType)]
    [InlineData("Playlist", PlaybackContext.PlaylistType)]
    [InlineData(" ARTIST ", PlaybackContext.ArtistType)]
    [InlineData("genre", PlaybackContext.GenreType)]
    [InlineData("mood", PlaybackContext.MoodType)]
    [InlineData("radio", PlaybackContext.RadioType)]
    public void From_Should_CreateContext_When_ExternalIdIsGiven(string type, string expectedType)
    {
        // Arrange
        var externalId = Guid.NewGuid();

        // Act
        var context = PlaybackContext.From(type, externalId);

        // Assert
        context.Type.Should().Be(expectedType);
        context.ExternalId.Should().Be(externalId);
        PlaybackContext.IsValid(type, externalId).Should().BeTrue();
    }

    [Theory]
    [InlineData("album")]
    [InlineData("playlist")]
    [InlineData("artist")]
    [InlineData("genre")]
    [InlineData("mood")]
    [InlineData("radio")]
    [InlineData("podcast")]
    public void From_Should_ThrowException_When_ContextIsInvalid(string type)
    {
        // Act
        Action act = () => PlaybackContext.From(type, null);

        // Assert
        act.Should().Throw<InvalidPlaybackContextDomainException>();
        PlaybackContext.IsValid(type, null).Should().BeFalse();
    }

    [Fact]
    public void From_Should_DropExternalId_When_ContextIsSearch()
    {
        // Act
        var context = PlaybackContext.From("search", Guid.NewGuid());

        // Assert
        context.Should().Be(PlaybackContext.Search());
        context.ExternalId.Should().BeNull();
    }
}
