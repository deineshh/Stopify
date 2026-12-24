using FluentAssertions;
using Moq;
using SpotifyClone.Catalog.Application.Abstractions.Data;
using SpotifyClone.Catalog.Application.Errors;
using SpotifyClone.Catalog.Application.Features.Artists.Queries;
using SpotifyClone.Catalog.Application.Features.Artists.Queries.GetDetails;
using SpotifyClone.Catalog.Domain.Aggregates.Artists.Enums;
using SpotifyClone.Catalog.Domain.Aggregates.Artists.ValueObjects;
using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Primitives;
using SpotifyClone.Shared.BuildingBlocks.Application.Auth;
using SpotifyClone.Shared.BuildingBlocks.Application.Results;

namespace SpotifyClone.Catalog.Application.Tests.Features.Artists.Queries.GetDetails;

public sealed class GetArtistDetailsQueryHandlerTests
{
    private readonly Mock<IArtistReadService> _artistReadService = new();
    private readonly Mock<ICurrentUser> _currentUser = new();

    private readonly ArtistId _artistId = ArtistId.New();
    private readonly Guid _ownerId = Guid.NewGuid();

    private readonly GetArtistDetailsQueryHandler _handler;

    public GetArtistDetailsQueryHandlerTests()
    {
        // A guest, whose ID can't be read.
        _currentUser.SetupGet(x => x.Id)
            .Throws<InvalidOperationException>();

        _handler = new GetArtistDetailsQueryHandler(_artistReadService.Object, _currentUser.Object);
    }

    [Fact]
    public async Task Handle_Should_ReturnArtist_When_UserIsNotAuthenticated()
    {
        // Arrange
        SetupArtist(ArtistStatus.NotVerified);

        // Act
        Result<ArtistDetails> result = await _handler.Handle(
            new GetArtistDetailsQuery(_artistId.Value), CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
    }

    [Fact]
    public async Task Handle_Should_ReturnFailure_When_ArtistIsBanned_And_UserIsNotAuthenticated()
    {
        // Arrange
        SetupArtist(ArtistStatus.Banned);

        // Act
        Result<ArtistDetails> result = await _handler.Handle(
            new GetArtistDetailsQuery(_artistId.Value), CancellationToken.None);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Errors.Should().ContainSingle(e => e == ArtistErrors.Banned);
    }

    [Fact]
    public async Task Handle_Should_ReturnFailure_When_ArtistIsBanned_And_UserIsNotTheOwner()
    {
        // Arrange
        SetupArtist(ArtistStatus.Banned);
        SignIn(Guid.NewGuid());

        // Act
        Result<ArtistDetails> result = await _handler.Handle(
            new GetArtistDetailsQuery(_artistId.Value), CancellationToken.None);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Errors.Should().ContainSingle(e => e == ArtistErrors.Banned);
    }

    [Fact]
    public async Task Handle_Should_ReturnBannedArtist_When_UserIsTheOwner()
    {
        // Arrange
        SetupArtist(ArtistStatus.Banned);
        SignIn(_ownerId);

        // Act
        Result<ArtistDetails> result = await _handler.Handle(
            new GetArtistDetailsQuery(_artistId.Value), CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
    }

    [Fact]
    public async Task Handle_Should_ReturnBannedArtist_When_UserIsAdmin()
    {
        // Arrange
        SetupArtist(ArtistStatus.Banned);
        SignIn(Guid.NewGuid());
        _currentUser.Setup(x => x.IsInRole(UserRoles.Admin))
            .Returns(true);

        // Act
        Result<ArtistDetails> result = await _handler.Handle(
            new GetArtistDetailsQuery(_artistId.Value), CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
    }

    private void SetupArtist(ArtistStatus status)
        => _artistReadService
            .Setup(x => x.GetDetailsAsync(_artistId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ArtistDetails(
                _artistId.Value, "Artist", null, _ownerId, status.Value, null, null, []));

    private void SignIn(Guid userId)
    {
        _currentUser.SetupGet(x => x.IsAuthenticated)
            .Returns(true);
        _currentUser.SetupGet(x => x.Id)
            .Returns(userId);
    }
}
