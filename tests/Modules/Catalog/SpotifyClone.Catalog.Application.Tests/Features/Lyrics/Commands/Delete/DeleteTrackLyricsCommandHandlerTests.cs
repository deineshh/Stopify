using FluentAssertions;
using Moq;
using SpotifyClone.Catalog.Application.Abstractions;
using SpotifyClone.Catalog.Application.Errors;
using SpotifyClone.Catalog.Application.Features.Lyrics.Commands.Delete;
using SpotifyClone.Catalog.Domain.Aggregates.Albums.ValueObjects;
using SpotifyClone.Catalog.Domain.Aggregates.Artists;
using SpotifyClone.Catalog.Domain.Aggregates.Artists.ValueObjects;
using SpotifyClone.Catalog.Domain.Aggregates.Genres.ValueObjects;
using SpotifyClone.Catalog.Domain.Aggregates.Lyrics;
using SpotifyClone.Catalog.Domain.Aggregates.Moods.ValueObjects;
using SpotifyClone.Catalog.Domain.Aggregates.Tracks;
using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Primitives;
using SpotifyClone.Shared.BuildingBlocks.Application.Results;
using SpotifyClone.Shared.Kernel.IDs;

namespace SpotifyClone.Catalog.Application.Tests.Features.Lyrics.Commands.Delete;

public sealed class DeleteTrackLyricsCommandHandlerTests
{
    private readonly Mock<ICatalogUnitOfWork> _unit = new();
    private readonly Mock<ITrackRepository> _tracks = new();
    private readonly Mock<IArtistRepository> _artists = new();
    private readonly Mock<ITrackLyricsRepository> _lyrics = new();
    private readonly Mock<ILyricsSearchRepository> _searches = new();
    private readonly Mock<ICurrentUser> _currentUser = new();

    private readonly UserId _userId = UserId.New();
    private readonly Track _track;

    private readonly DeleteTrackLyricsCommandHandler _handler;

    public DeleteTrackLyricsCommandHandlerTests()
    {
        var artist = Artist.Create(ArtistId.New(), "Artist", _userId);
        _track = Track.Create(
            TrackId.New(), "Track", false, AlbumId.New(), false, [artist.Id], [], [GenreId.New()], [MoodId.New()]);

        _unit.SetupGet(x => x.Tracks).Returns(_tracks.Object);
        _unit.SetupGet(x => x.Artists).Returns(_artists.Object);
        _unit.SetupGet(x => x.Lyrics).Returns(_lyrics.Object);
        _unit.SetupGet(x => x.LyricsSearches).Returns(_searches.Object);

        _tracks
            .Setup(x => x.GetByIdAsync(_track.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(_track);
        _artists
            .Setup(x => x.GetAllByIdsAsync(It.IsAny<IEnumerable<ArtistId>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([artist]);

        _currentUser.SetupGet(x => x.IsAuthenticated)
            .Returns(true);
        _currentUser.SetupGet(x => x.Id)
            .Returns(_userId.Value);

        _handler = new DeleteTrackLyricsCommandHandler(_unit.Object, _currentUser.Object);
    }

    [Fact]
    public async Task Handle_Should_DeleteLyrics_And_StopLookingForThem()
    {
        // Arrange
        var lyrics = TrackLyrics.Create(_track.Id, [new("A line", null)]);
        _lyrics
            .Setup(x => x.GetByTrackIdAsync(_track.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(lyrics);

        // Act
        Result<DeleteTrackLyricsCommandResult> result = await _handler.Handle(
            new DeleteTrackLyricsCommand(_track.Id.Value), CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();

        _lyrics.Verify(
            x => x.DeleteAsync(lyrics, It.IsAny<CancellationToken>()),
            Times.Once);
        _searches.Verify(
            x => x.AddAsync(
                It.Is<LyricsSearch>(s => s.Id == _track.Id && s.NextAttemptAt == null),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Handle_Should_ReturnSuccess_And_DeleteNothing_When_TrackHasNoLyrics()
    {
        // Act
        Result<DeleteTrackLyricsCommandResult> result = await _handler.Handle(
            new DeleteTrackLyricsCommand(_track.Id.Value), CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();

        _lyrics.Verify(
            x => x.DeleteAsync(It.IsAny<TrackLyrics>(), It.IsAny<CancellationToken>()),
            Times.Never);
        _searches.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Handle_Should_ReturnFailure_When_TrackDoesNotExist()
    {
        // Act
        Result<DeleteTrackLyricsCommandResult> result = await _handler.Handle(
            new DeleteTrackLyricsCommand(Guid.NewGuid()), CancellationToken.None);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Errors.Should().ContainSingle(e => e == TrackErrors.NotFound);

        _lyrics.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Handle_Should_ReturnFailure_When_TrackIsOwnedBySomeoneElse()
    {
        // Arrange
        _currentUser.SetupGet(x => x.Id)
            .Returns(Guid.NewGuid());

        // Act
        Result<DeleteTrackLyricsCommandResult> result = await _handler.Handle(
            new DeleteTrackLyricsCommand(_track.Id.Value), CancellationToken.None);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Errors.Should().ContainSingle(e => e == TrackErrors.NotOwned);

        _lyrics.VerifyNoOtherCalls();
    }
}
