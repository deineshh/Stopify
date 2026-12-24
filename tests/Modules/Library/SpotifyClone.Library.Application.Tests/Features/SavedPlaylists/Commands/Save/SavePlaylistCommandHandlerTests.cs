using FluentAssertions;
using Moq;
using SpotifyClone.Library.Application.Abstractions;
using SpotifyClone.Library.Application.Errors;
using SpotifyClone.Library.Application.Features.SavedPlaylists.Commands.Save;
using SpotifyClone.Library.Domain.Aggregates.SavedPlaylists;
using SpotifyClone.Library.Domain.Aggregates.SavedPlaylists.ValueObjects;
using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Primitives;
using SpotifyClone.Shared.BuildingBlocks.Application.Results;
using SpotifyClone.Shared.Kernel.IDs;

namespace SpotifyClone.Library.Application.Tests.Features.SavedPlaylists.Commands.Save;

public sealed class SavePlaylistCommandHandlerTests
{
    private readonly Mock<ILibraryUnitOfWork> _unit = new();
    private readonly Mock<ISavedPlaylistRepository> _savedPlaylists = new();
    private readonly Mock<ICurrentUser> _currentUser = new();

    private readonly UserId _userId = UserId.New();
    private readonly PlaylistId _playlistId = PlaylistId.From(Guid.NewGuid());

    private readonly SavePlaylistCommandHandler _handler;

    public SavePlaylistCommandHandlerTests()
    {
        _unit.SetupGet(x => x.SavedPlaylists)
            .Returns(_savedPlaylists.Object);

        _currentUser.SetupGet(x => x.IsAuthenticated)
            .Returns(true);
        _currentUser.SetupGet(x => x.Id)
            .Returns(_userId.Value);

        _handler = new SavePlaylistCommandHandler(_unit.Object, _currentUser.Object);
    }

    [Fact]
    public async Task Handle_Should_SavePlaylist_When_ItIsNotSavedYet()
    {
        // Arrange
        var command = new SavePlaylistCommand(_playlistId.Value);

        // Act
        Result<SavePlaylistCommandResult> result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();

        _savedPlaylists.Verify(
            x => x.AddAsync(
                It.Is<SavedPlaylist>(s => s.UserId == _userId && s.PlaylistId == _playlistId),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Handle_Should_ReturnSuccess_And_AddNothing_When_PlaylistIsAlreadySaved()
    {
        // Arrange
        _savedPlaylists
            .Setup(x => x.GetAsync(_userId, _playlistId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(SavedPlaylist.Create(SavedPlaylistId.New(), _userId, _playlistId));

        var command = new SavePlaylistCommand(_playlistId.Value);

        // Act
        Result<SavePlaylistCommandResult> result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();

        _savedPlaylists.Verify(
            x => x.AddAsync(It.IsAny<SavedPlaylist>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task Handle_Should_ReturnFailure_When_UserIsNotAuthenticated()
    {
        // Arrange
        _currentUser.SetupGet(x => x.IsAuthenticated)
            .Returns(false);

        var command = new SavePlaylistCommand(_playlistId.Value);

        // Act
        Result<SavePlaylistCommandResult> result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Errors.Should().ContainSingle(e => e == LibraryErrors.NotLoggedIn);

        _savedPlaylists.VerifyNoOtherCalls();
    }
}
