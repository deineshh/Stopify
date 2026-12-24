using FluentAssertions;
using Moq;
using SpotifyClone.Catalog.Application.Abstractions;
using SpotifyClone.Catalog.Application.Errors;
using SpotifyClone.Catalog.Application.Features.Lyrics.Commands.Update;
using SpotifyClone.Catalog.Domain.Aggregates.Albums.ValueObjects;
using SpotifyClone.Catalog.Domain.Aggregates.Artists;
using SpotifyClone.Catalog.Domain.Aggregates.Artists.ValueObjects;
using SpotifyClone.Catalog.Domain.Aggregates.Genres.ValueObjects;
using SpotifyClone.Catalog.Domain.Aggregates.Lyrics;
using SpotifyClone.Catalog.Domain.Aggregates.Lyrics.Exceptions;
using SpotifyClone.Catalog.Domain.Aggregates.Lyrics.ValueObjects;
using SpotifyClone.Catalog.Domain.Aggregates.Moods.ValueObjects;
using SpotifyClone.Catalog.Domain.Aggregates.Tracks;
using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Primitives;
using SpotifyClone.Shared.BuildingBlocks.Application.Auth;
using SpotifyClone.Shared.BuildingBlocks.Application.Results;
using SpotifyClone.Shared.Kernel.IDs;

namespace SpotifyClone.Catalog.Application.Tests.Features.Lyrics.Commands.Update;

public sealed class UpdateTrackLyricsCommandHandlerTests
{
    private readonly Mock<ICatalogUnitOfWork> _unit = new();
    private readonly Mock<ITrackRepository> _tracks = new();
    private readonly Mock<IArtistRepository> _artists = new();
    private readonly Mock<ITrackLyricsRepository> _lyrics = new();
    private readonly Mock<ICurrentUser> _currentUser = new();

    private readonly UserId _userId = UserId.New();
    private readonly Track _track;

    private readonly UpdateTrackLyricsCommandHandler _handler;

    public UpdateTrackLyricsCommandHandlerTests()
    {
        var artist = Artist.Create(ArtistId.New(), "Artist", _userId);
        _track = Track.Create(
            TrackId.New(), "Track", false, AlbumId.New(), false, [artist.Id], [], [GenreId.New()], [MoodId.New()]);

        _unit.SetupGet(x => x.Tracks).Returns(_tracks.Object);
        _unit.SetupGet(x => x.Artists).Returns(_artists.Object);
        _unit.SetupGet(x => x.Lyrics).Returns(_lyrics.Object);

        _tracks
            .Setup(x => x.GetByIdAsync(_track.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(_track);
        _artists
            .Setup(x => x.GetAllByIdsAsync(It.IsAny<IEnumerable<ArtistId>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([artist]);

        SignIn(_userId);

        _handler = new UpdateTrackLyricsCommandHandler(_unit.Object, _currentUser.Object);
    }

    [Fact]
    public async Task Handle_Should_AddLyrics_When_TrackHasNone()
    {
        // Arrange
        var command = new UpdateTrackLyricsCommand(_track.Id.Value, [new("First line", 0), new("Second line", 900)]);

        // Act
        Result<UpdateTrackLyricsCommandResult> result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();

        _lyrics.Verify(
            x => x.AddAsync(
                It.Is<TrackLyrics>(l => l.Id == _track.Id && l.IsSynced && l.Lines.Length == 2),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Handle_Should_ReplaceLines_And_AddNothing_When_TrackHasLyrics()
    {
        // Arrange
        TrackLyrics lyrics = SetupLyrics();

        var command = new UpdateTrackLyricsCommand(_track.Id.Value, [new("New line", null)]);

        // Act
        Result<UpdateTrackLyricsCommandResult> result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        lyrics.Lines.Should().Equal(new LyricsLine("New line", null));

        _lyrics.Verify(
            x => x.AddAsync(It.IsAny<TrackLyrics>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task Handle_Should_ThrowException_When_LinesBreakRules()
    {
        // Arrange
        var command = new UpdateTrackLyricsCommand(_track.Id.Value, [new("First line", 0), new("Second line", null)]);

        // Act
        Func<Task> act = () => _handler.Handle(command, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<InvalidLyricsDomainException>();
    }

    [Fact]
    public async Task Handle_Should_ReturnFailure_When_TrackDoesNotExist()
    {
        // Arrange
        var command = new UpdateTrackLyricsCommand(Guid.NewGuid(), [new("First line", null)]);

        // Act
        Result<UpdateTrackLyricsCommandResult> result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Errors.Should().ContainSingle(e => e == TrackErrors.NotFound);

        _lyrics.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Handle_Should_ReturnFailure_When_TrackIsOwnedBySomeoneElse()
    {
        // Arrange
        SignIn(UserId.New());

        var command = new UpdateTrackLyricsCommand(_track.Id.Value, [new("First line", null)]);

        // Act
        Result<UpdateTrackLyricsCommandResult> result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Errors.Should().ContainSingle(e => e == TrackErrors.NotOwned);

        _lyrics.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Handle_Should_AddLyrics_When_UserIsAdmin()
    {
        // Arrange
        SignIn(UserId.New());
        _currentUser.Setup(x => x.IsInRole(UserRoles.Admin))
            .Returns(true);

        var command = new UpdateTrackLyricsCommand(_track.Id.Value, [new("First line", null)]);

        // Act
        Result<UpdateTrackLyricsCommandResult> result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
    }

    private void SignIn(UserId userId)
    {
        _currentUser.SetupGet(x => x.IsAuthenticated)
            .Returns(true);
        _currentUser.SetupGet(x => x.Id)
            .Returns(userId.Value);
    }

    private TrackLyrics SetupLyrics()
    {
        var lyrics = TrackLyrics.Create(_track.Id, [new("Old line", 0)]);

        _lyrics
            .Setup(x => x.GetByTrackIdAsync(_track.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(lyrics);

        return lyrics;
    }
}
