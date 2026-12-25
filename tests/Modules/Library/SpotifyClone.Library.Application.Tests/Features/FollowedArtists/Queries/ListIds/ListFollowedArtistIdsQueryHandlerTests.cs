using FluentAssertions;
using Moq;
using SpotifyClone.Library.Application.Abstractions.Data;
using SpotifyClone.Library.Application.Errors;
using SpotifyClone.Library.Application.Features.FollowedArtists.Queries;
using SpotifyClone.Library.Application.Features.FollowedArtists.Queries.ListIds;
using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Primitives;
using SpotifyClone.Shared.BuildingBlocks.Application.Results;
using SpotifyClone.Shared.Kernel.IDs;

namespace SpotifyClone.Library.Application.Tests.Features.FollowedArtists.Queries.ListIds;

public sealed class ListFollowedArtistIdsQueryHandlerTests
{
    private readonly Mock<IFollowedArtistReadService> _followedArtistReadService = new();
    private readonly Mock<ICurrentUser> _currentUser = new();

    private readonly ListFollowedArtistIdsQueryHandler _handler;

    public ListFollowedArtistIdsQueryHandlerTests()
        => _handler = new ListFollowedArtistIdsQueryHandler(
            _followedArtistReadService.Object,
            _currentUser.Object);

    [Fact]
    public async Task Handle_Should_ReturnAllArtistsFollowedByCurrentUser()
    {
        // Arrange
        var userId = UserId.New();
        Guid[] artistIds = [Guid.NewGuid(), Guid.NewGuid()];

        _currentUser.SetupGet(x => x.IsAuthenticated)
            .Returns(true);
        _currentUser.SetupGet(x => x.Id)
            .Returns(userId.Value);
        _followedArtistReadService
            .Setup(x => x.ListIdsAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(artistIds);

        // Act
        Result<FollowedArtistIds> result = await _handler.Handle(
            new ListFollowedArtistIdsQuery(), CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.ArtistIds.Should().Equal(artistIds);
    }

    [Fact]
    public async Task Handle_Should_ReturnFailure_When_UserIsNotAuthenticated()
    {
        // Act
        Result<FollowedArtistIds> result = await _handler.Handle(
            new ListFollowedArtistIdsQuery(), CancellationToken.None);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Errors.Should().ContainSingle(e => e == LibraryErrors.NotLoggedIn);

        _followedArtistReadService.VerifyNoOtherCalls();
    }
}
