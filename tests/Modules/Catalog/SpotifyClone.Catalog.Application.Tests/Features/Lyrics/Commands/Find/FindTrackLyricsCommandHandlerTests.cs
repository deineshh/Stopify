using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using SpotifyClone.Catalog.Application.Abstractions;
using SpotifyClone.Catalog.Application.Abstractions.Data;
using SpotifyClone.Catalog.Application.Abstractions.Providers;
using SpotifyClone.Catalog.Application.Abstractions.Providers.Models;
using SpotifyClone.Catalog.Application.Errors;
using SpotifyClone.Catalog.Application.Features.Albums.Queries;
using SpotifyClone.Catalog.Application.Features.Lyrics.Commands.Find;
using SpotifyClone.Catalog.Application.Services;
using SpotifyClone.Catalog.Domain.Aggregates.Lyrics;
using SpotifyClone.Catalog.Domain.Aggregates.Lyrics.ValueObjects;
using SpotifyClone.Shared.BuildingBlocks.Application.Results;
using SpotifyClone.Shared.Kernel.IDs;

namespace SpotifyClone.Catalog.Application.Tests.Features.Lyrics.Commands.Find;

public sealed class FindTrackLyricsCommandHandlerTests
{
    private readonly Mock<ICatalogUnitOfWork> _unit = new();
    private readonly Mock<ITrackLyricsRepository> _lyrics = new();
    private readonly Mock<ILyricsSearchRepository> _searches = new();
    private readonly Mock<ITrackReadService> _trackReadService = new();
    private readonly Mock<IAlbumReadService> _albumReadService = new();
    private readonly Mock<ILyricsProvider> _provider = new();

    private readonly TrackId _trackId = TrackId.New();

    private readonly FindTrackLyricsCommandHandler _handler;

    public FindTrackLyricsCommandHandlerTests()
    {
        _unit.SetupGet(x => x.Lyrics).Returns(_lyrics.Object);
        _unit.SetupGet(x => x.LyricsSearches).Returns(_searches.Object);

        _trackReadService
            .Setup(x => x.GetDetailsAsync(_trackId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(LyricsTestData.Track(
                _trackId, LyricsTestData.Artist("First"), LyricsTestData.Artist("Second")));
        _albumReadService
            .Setup(x => x.GetSummaryByTrackId(_trackId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AlbumSummary(Guid.NewGuid(), "Album", null, "published", "album", null, []));

        _handler = new FindTrackLyricsCommandHandler(
            _unit.Object,
            _trackReadService.Object,
            new TrackLyricsFinder(_provider.Object, _albumReadService.Object),
            NullLogger<FindTrackLyricsCommandHandler>.Instance);
    }

    [Fact]
    public async Task Handle_Should_AddLyricsWithTheirProvider_When_Found()
    {
        // Arrange
        SetupProvider(new FoundLyrics("Provider", [new LyricsLine("A line", 1000)]));

        // Act
        Result<FindTrackLyricsCommandResult> result = await HandleAsync();

        // Assert
        result.Value.Outcome.Should().Be(LyricsSearchOutcome.Found);

        _lyrics.Verify(
            x => x.AddAsync(
                It.Is<TrackLyrics>(l => l.Id == _trackId && l.IsSynced && l.Provider == "Provider"),
                It.IsAny<CancellationToken>()),
            Times.Once);
        _searches.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Handle_Should_AskForTitleArtistsAlbumAndLength()
    {
        // Act
        await HandleAsync();

        // Assert
        _provider.Verify(
            x => x.FindAsync(
                It.Is<SongToFind>(s =>
                    s.Title == "Track" &&
                    s.Artists.SequenceEqual(new[] { "First", "Second" }) &&
                    s.Album == "Album" &&
                    s.Duration == TimeSpan.FromSeconds(180)),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Handle_Should_RememberToLookAgainLater_When_NotFound()
    {
        // Act
        Result<FindTrackLyricsCommandResult> result = await HandleAsync();

        // Assert
        result.Value.Outcome.Should().Be(LyricsSearchOutcome.NotFound);

        _searches.Verify(
            x => x.AddAsync(
                It.Is<LyricsSearch>(s => s.Id == _trackId && s.Attempts == 1 && s.NextAttemptAt > DateTimeOffset.UtcNow),
                It.IsAny<CancellationToken>()),
            Times.Once);
        VerifyNothingAdded();
    }

    [Fact]
    public async Task Handle_Should_CountAttempts_When_NotFoundAgain()
    {
        // Arrange
        LyricsSearch search = SetupSearch();
        search.MarkAsNotFound();

        // Act
        await HandleAsync();

        // Assert
        search.Attempts.Should().Be(2);
        _searches.Verify(
            x => x.AddAsync(It.IsAny<LyricsSearch>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task Handle_Should_NeverLookAgain_When_TrackIsInstrumental()
    {
        // Arrange
        LyricsSearch search = SetupSearch();
        SetupProvider(new FoundLyrics("Provider", []));

        // Act
        Result<FindTrackLyricsCommandResult> result = await HandleAsync();

        // Assert
        result.Value.Outcome.Should().Be(LyricsSearchOutcome.NotFound);
        search.NextAttemptAt.Should().BeNull();
        VerifyNothingAdded();
    }

    [Fact]
    public async Task Handle_Should_Postpone_When_ProviderIsUnavailable()
    {
        // Arrange
        LyricsSearch search = SetupSearch();
        _provider
            .Setup(x => x.FindAsync(It.IsAny<SongToFind>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new LyricsProviderUnavailableException("No answer."));

        // Act
        Result<FindTrackLyricsCommandResult> result = await HandleAsync();

        // Assert
        // A success, because failures aren't committed.
        result.IsSuccess.Should().BeTrue();
        result.Value.Outcome.Should().Be(LyricsSearchOutcome.ProviderUnavailable);
        search.Attempts.Should().Be(0);
        search.NextAttemptAt.Should().BeAfter(DateTimeOffset.UtcNow);
    }

    [Fact]
    public async Task Handle_Should_NotAskProvider_When_TrackHasLyrics()
    {
        // Arrange
        _lyrics
            .Setup(x => x.GetByTrackIdAsync(_trackId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(TrackLyrics.Create(_trackId, [new("A line", null)]));

        // Act
        Result<FindTrackLyricsCommandResult> result = await HandleAsync();

        // Assert
        result.Value.Outcome.Should().Be(LyricsSearchOutcome.Found);
        _provider.VerifyNoOtherCalls();
        VerifyNothingAdded();
    }

    [Fact]
    public async Task Handle_Should_ReturnFailure_When_TrackDoesNotExist()
    {
        // Act
        Result<FindTrackLyricsCommandResult> result = await _handler.Handle(
            new FindTrackLyricsCommand(Guid.NewGuid()), CancellationToken.None);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Errors.Should().ContainSingle(e => e == TrackErrors.NotFound);
        _provider.VerifyNoOtherCalls();
    }

    private Task<Result<FindTrackLyricsCommandResult>> HandleAsync()
        => _handler.Handle(new FindTrackLyricsCommand(_trackId.Value), CancellationToken.None);

    private void SetupProvider(FoundLyrics lyrics)
        => _provider
            .Setup(x => x.FindAsync(It.IsAny<SongToFind>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(lyrics);

    private LyricsSearch SetupSearch()
    {
        var search = LyricsSearch.Create(_trackId);

        _searches
            .Setup(x => x.GetByTrackIdAsync(_trackId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(search);

        return search;
    }

    private void VerifyNothingAdded()
        => _lyrics.Verify(
            x => x.AddAsync(It.IsAny<TrackLyrics>(), It.IsAny<CancellationToken>()),
            Times.Never);
}
