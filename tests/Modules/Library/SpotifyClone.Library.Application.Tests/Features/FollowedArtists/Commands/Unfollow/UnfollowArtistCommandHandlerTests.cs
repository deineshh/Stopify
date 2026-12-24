using FluentAssertions;
using Moq;
using SpotifyClone.Library.Application.Abstractions;
using SpotifyClone.Library.Application.Errors;
using SpotifyClone.Library.Application.Features.FollowedArtists.Commands.Unfollow;
using SpotifyClone.Library.Domain.Aggregates.FollowedArtists;
using SpotifyClone.Library.Domain.Aggregates.FollowedArtists.ValueObjects;
using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Primitives;
using SpotifyClone.Shared.BuildingBlocks.Application.Results;
using SpotifyClone.Shared.Kernel.IDs;

namespace SpotifyClone.Library.Application.Tests.Features.FollowedArtists.Commands.Unfollow;

public sealed class UnfollowArtistCommandHandlerTests
{
    private readonly Mock<ILibraryUnitOfWork> _unit = new();
    private readonly Mock<IFollowedArtistRepository> _followedArtists = new();
    private readonly Mock<ICurrentUser> _currentUser = new();

    private readonly UserId _userId = UserId.New();
    private readonly ArtistId _artistId = ArtistId.From(Guid.NewGuid());

    private readonly UnfollowArtistCommandHandler _handler;

    public UnfollowArtistCommandHandlerTests()
    {
        _unit.SetupGet(x => x.FollowedArtists)
            .Returns(_followedArtists.Object);

        _currentUser.SetupGet(x => x.IsAuthenticated)
            .Returns(true);
        _currentUser.SetupGet(x => x.Id)
            .Returns(_userId.Value);

        _handler = new UnfollowArtistCommandHandler(_unit.Object, _currentUser.Object);
    }

    [Fact]
    public async Task Handle_Should_UnfollowArtist_When_TheyAreFollowed()
    {
        // Arrange
        var followedArtist = FollowedArtist.Create(FollowedArtistId.New(), _userId, _artistId);
        _followedArtists
            .Setup(x => x.GetAsync(_userId, _artistId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(followedArtist);

        var command = new UnfollowArtistCommand(_artistId.Value);

        // Act
        Result<UnfollowArtistCommandResult> result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();

        _followedArtists.Verify(
            x => x.DeleteAsync(followedArtist, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Handle_Should_ReturnSuccess_And_RemoveNothing_When_ArtistIsNotFollowed()
    {
        // Arrange
        var command = new UnfollowArtistCommand(_artistId.Value);

        // Act
        Result<UnfollowArtistCommandResult> result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();

        _followedArtists.Verify(
            x => x.DeleteAsync(It.IsAny<FollowedArtist>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task Handle_Should_ReturnFailure_When_UserIsNotAuthenticated()
    {
        // Arrange
        _currentUser.SetupGet(x => x.IsAuthenticated)
            .Returns(false);

        var command = new UnfollowArtistCommand(_artistId.Value);

        // Act
        Result<UnfollowArtistCommandResult> result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Errors.Should().ContainSingle(e => e == LibraryErrors.NotLoggedIn);

        _followedArtists.VerifyNoOtherCalls();
    }
}
