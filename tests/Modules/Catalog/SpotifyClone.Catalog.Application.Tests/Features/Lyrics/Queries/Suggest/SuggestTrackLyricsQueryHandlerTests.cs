using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using SpotifyClone.Catalog.Application.Abstractions.Data;
using SpotifyClone.Catalog.Application.Abstractions.Providers;
using SpotifyClone.Catalog.Application.Abstractions.Providers.Models;
using SpotifyClone.Catalog.Application.Errors;
using SpotifyClone.Catalog.Application.Features.Lyrics.Queries;
using SpotifyClone.Catalog.Application.Features.Lyrics.Queries.Suggest;
using SpotifyClone.Catalog.Application.Models;
using SpotifyClone.Catalog.Application.Services;
using SpotifyClone.Catalog.Domain.Aggregates.Lyrics.ValueObjects;
using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Primitives;
using SpotifyClone.Shared.BuildingBlocks.Application.Results;
using SpotifyClone.Shared.Kernel.IDs;

namespace SpotifyClone.Catalog.Application.Tests.Features.Lyrics.Queries.Suggest;

public sealed class SuggestTrackLyricsQueryHandlerTests
{
    private readonly Mock<ITrackReadService> _trackReadService = new();
    private readonly Mock<ILyricsProvider> _provider = new();
    private readonly Mock<ICurrentUser> _currentUser = new();

    private readonly TrackId _trackId = TrackId.New();
    private readonly Guid _userId = Guid.NewGuid();

    private readonly SuggestTrackLyricsQueryHandler _handler;

    public SuggestTrackLyricsQueryHandlerTests()
    {
        _trackReadService
            .Setup(x => x.GetDetailsAsync(_trackId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(LyricsTestData.Track(_trackId, LyricsTestData.Artist(ownerId: _userId)));

        _currentUser.SetupGet(x => x.IsAuthenticated)
            .Returns(true);
        _currentUser.SetupGet(x => x.Id)
            .Returns(_userId);

        _handler = new SuggestTrackLyricsQueryHandler(
            _trackReadService.Object,
            new TrackLyricsFinder(_provider.Object, Mock.Of<IAlbumReadService>()),
            _currentUser.Object,
            NullLogger<SuggestTrackLyricsQueryHandler>.Instance);
    }

    [Fact]
    public async Task Handle_Should_ReturnWhatTheProviderFound()
    {
        // Arrange
        SetupProvider(new FoundLyrics("Provider", [new LyricsLine("", 0), new LyricsLine("A line", 1000)]));

        // Act
        Result<LyricsSuggestion> result = await HandleAsync(_trackId);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.IsSynced.Should().BeTrue();
        result.Value.Provider.Should().Be("Provider");
        result.Value.Lines.Should().Equal(new LyricsLineDetails("", 0), new LyricsLineDetails("A line", 1000));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Handle_Should_ReturnFailure_When_ThereAreNoLyrics(bool isInstrumental)
    {
        // Arrange
        SetupProvider(isInstrumental ? new FoundLyrics("Provider", []) : null);

        // Act
        Result<LyricsSuggestion> result = await HandleAsync(_trackId);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Errors.Should().ContainSingle(e => e == LyricsErrors.NotFound);
    }

    [Fact]
    public async Task Handle_Should_ReturnFailure_When_ProviderIsUnavailable()
    {
        // Arrange
        _provider
            .Setup(x => x.FindAsync(It.IsAny<SongToFind>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new LyricsProviderUnavailableException("No answer."));

        // Act
        Result<LyricsSuggestion> result = await HandleAsync(_trackId);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Errors.Should().ContainSingle(e => e == LyricsErrors.ProviderUnavailable);
    }

    [Fact]
    public async Task Handle_Should_NotAskProvider_When_TrackIsOwnedBySomeoneElse()
    {
        // Arrange
        _currentUser.SetupGet(x => x.Id)
            .Returns(Guid.NewGuid());

        // Act
        Result<LyricsSuggestion> result = await HandleAsync(_trackId);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Errors.Should().ContainSingle(e => e == TrackErrors.NotOwned);
        _provider.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Handle_Should_ReturnFailure_When_TrackDoesNotExist()
    {
        // Act
        Result<LyricsSuggestion> result = await HandleAsync(TrackId.New());

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Errors.Should().ContainSingle(e => e == TrackErrors.NotFound);
    }

    private Task<Result<LyricsSuggestion>> HandleAsync(TrackId trackId)
        => _handler.Handle(new SuggestTrackLyricsQuery(trackId.Value), CancellationToken.None);

    private void SetupProvider(FoundLyrics? lyrics)
        => _provider
            .Setup(x => x.FindAsync(It.IsAny<SongToFind>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(lyrics);
}
