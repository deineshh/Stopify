using FluentAssertions;
using Moq;
using SpotifyClone.Library.Application.Abstractions;
using SpotifyClone.Library.Application.Errors;
using SpotifyClone.Library.Application.Features.SavedAlbums.Commands.Remove;
using SpotifyClone.Library.Domain.Aggregates.SavedAlbums;
using SpotifyClone.Library.Domain.Aggregates.SavedAlbums.ValueObjects;
using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Primitives;
using SpotifyClone.Shared.BuildingBlocks.Application.Results;
using SpotifyClone.Shared.Kernel.IDs;

namespace SpotifyClone.Library.Application.Tests.Features.SavedAlbums.Commands.Remove;

public sealed class RemoveSavedAlbumCommandHandlerTests
{
    private readonly Mock<ILibraryUnitOfWork> _unit = new();
    private readonly Mock<ISavedAlbumRepository> _savedAlbums = new();
    private readonly Mock<ICurrentUser> _currentUser = new();

    private readonly UserId _userId = UserId.New();
    private readonly AlbumId _albumId = AlbumId.From(Guid.NewGuid());

    private readonly RemoveSavedAlbumCommandHandler _handler;

    public RemoveSavedAlbumCommandHandlerTests()
    {
        _unit.SetupGet(x => x.SavedAlbums)
            .Returns(_savedAlbums.Object);

        _currentUser.SetupGet(x => x.IsAuthenticated)
            .Returns(true);
        _currentUser.SetupGet(x => x.Id)
            .Returns(_userId.Value);

        _handler = new RemoveSavedAlbumCommandHandler(_unit.Object, _currentUser.Object);
    }

    [Fact]
    public async Task Handle_Should_RemoveAlbum_When_ItIsSaved()
    {
        // Arrange
        var savedAlbum = SavedAlbum.Create(SavedAlbumId.New(), _userId, _albumId);
        _savedAlbums
            .Setup(x => x.GetAsync(_userId, _albumId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(savedAlbum);

        var command = new RemoveSavedAlbumCommand(_albumId.Value);

        // Act
        Result<RemoveSavedAlbumCommandResult> result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();

        _savedAlbums.Verify(
            x => x.DeleteAsync(savedAlbum, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Handle_Should_ReturnSuccess_And_RemoveNothing_When_AlbumIsNotSaved()
    {
        // Arrange
        var command = new RemoveSavedAlbumCommand(_albumId.Value);

        // Act
        Result<RemoveSavedAlbumCommandResult> result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();

        _savedAlbums.Verify(
            x => x.DeleteAsync(It.IsAny<SavedAlbum>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task Handle_Should_ReturnFailure_When_UserIsNotAuthenticated()
    {
        // Arrange
        _currentUser.SetupGet(x => x.IsAuthenticated)
            .Returns(false);

        var command = new RemoveSavedAlbumCommand(_albumId.Value);

        // Act
        Result<RemoveSavedAlbumCommandResult> result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Errors.Should().ContainSingle(e => e == LibraryErrors.NotLoggedIn);

        _savedAlbums.VerifyNoOtherCalls();
    }
}
