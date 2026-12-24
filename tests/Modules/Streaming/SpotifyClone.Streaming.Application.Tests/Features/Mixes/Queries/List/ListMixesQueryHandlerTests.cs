using FluentAssertions;
using Moq;
using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Primitives;
using SpotifyClone.Shared.BuildingBlocks.Application.Errors;
using SpotifyClone.Shared.BuildingBlocks.Application.Results;
using SpotifyClone.Shared.Kernel.IDs;
using SpotifyClone.Shared.ModuleRequests.Catalog.Tracks;
using SpotifyClone.Streaming.Application.Abstractions.Clients;
using SpotifyClone.Streaming.Application.Abstractions.Data;
using SpotifyClone.Streaming.Application.Errors;
using SpotifyClone.Streaming.Application.Features.Mixes.Queries;
using SpotifyClone.Streaming.Application.Features.Mixes.Queries.List;
using SpotifyClone.Streaming.Application.Features.Playback.Queries;
using SpotifyClone.Streaming.Domain.Services;

namespace SpotifyClone.Streaming.Application.Tests.Features.Mixes.Queries.List;

public sealed class ListMixesQueryHandlerTests
{
    /// <summary>What two songs with the same genre have in common, and two with only the same mood.</summary>
    private const int SameGenre = 2;
    private const int SameMood = 1;

    private readonly UserId _userId = UserId.New();

    private readonly Mock<ICatalogModuleStreamingClient> _catalogClient = new();
    private readonly Mock<IPlaybackHistoryEntryReadService> _playbackHistoryEntryReadService = new();
    private readonly Mock<IUserMixStore> _userMixStore = new();
    private readonly Mock<ICurrentUser> _currentUser = new();

    private readonly ListMixesQueryHandler _handler;

    public ListMixesQueryHandlerTests()
    {
        _handler = new ListMixesQueryHandler(
            _catalogClient.Object,
            _playbackHistoryEntryReadService.Object,
            _userMixStore.Object,
            _currentUser.Object);

        _currentUser.SetupGet(x => x.IsAuthenticated).Returns(true);
        _currentUser.SetupGet(x => x.Id).Returns(_userId.Value);
        _catalogClient
            .Setup(x => x.FindSimilarTracksAsync(It.IsAny<Guid>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Failure<IReadOnlyList<SimilarTrackModuleDto>>(CommonErrors.NotFound("Track", "Track")));
        _playbackHistoryEntryReadService
            .Setup(x => x.ListMostPlayedTracksAsync(
                It.IsAny<IReadOnlyCollection<TrackId>>(), It.IsAny<DateTimeOffset>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);
    }

    [Fact]
    public async Task Handle_Should_MakeOneDailyMixForEachKindOfMusic()
    {
        // Arrange
        Guid[] rock = CreateIds(12);
        Guid[] jazz = CreateIds(12);
        SetupPlayed([.. rock[..4], .. jazz[..4]]);
        SetupKind(rock, jazz);
        SetupKind(jazz, rock);

        // Act
        IReadOnlyList<MixDetails> mixes = await HandleAsync();

        // Assert
        MixDetails[] daily = [.. mixes.Where(m => m.Type == MixType.Daily)];
        daily.Select(m => m.Number).Should().Equal(1, 2);
        daily[0].TrackIds.Should().BeEquivalentTo(rock);
        daily[1].TrackIds.Should().BeEquivalentTo(jazz);
    }

    [Fact]
    public async Task Handle_Should_PutWhatFitsNowhereInOneDailyMix()
    {
        // Arrange
        Guid[] played = CreateIds(11);
        SetupPlayed(played);
        foreach (Guid trackId in played[1..])
        {
            SetupSimilar(trackId, []);
        }

        // Act
        IReadOnlyList<MixDetails> mixes = await HandleAsync();

        // Assert
        mixes.Single(m => m.Type == MixType.Daily).TrackIds.Should().BeEquivalentTo(played);
        mixes.Should().NotContain(m => m.Type == MixType.Discover);
    }

    [Fact]
    public async Task Handle_Should_OnlyOfferUnheardSongsToDiscover()
    {
        // Arrange
        Guid[] rock = CreateIds(12);
        Guid[] sameMood = CreateIds(2);
        SetupPlayed(rock[..5]);
        SetupKind(rock, sameMood);

        // Act
        IReadOnlyList<MixDetails> mixes = await HandleAsync();

        // Assert
        mixes.Single(m => m.Type == MixType.Discover).TrackIds.Should().BeEquivalentTo([.. rock[5..], .. sameMood]);
    }

    [Fact]
    public async Task Handle_Should_PutWhatIsPlayedOftenLatelyOnRepeat()
    {
        // Arrange
        Guid[] trackIds = CreateIds(8);
        SetupPlays([.. trackIds.Select((id, index) => new TrackPlaysSummary(id, index < 6 ? 9 - index : 1, 20))]);

        // Act
        IReadOnlyList<MixDetails> mixes = await HandleAsync();

        // Assert
        mixes.Single(m => m.Type == MixType.OnRepeat).TrackIds.Should().Equal(trackIds[..6]);
    }

    [Fact]
    public async Task Handle_Should_KeepIds_When_SongsChange()
    {
        // Arrange
        SetupPlayed(CreateIds(10));
        IReadOnlyList<MixDetails> today = await HandleAsync();
        SetupPlayed(CreateIds(10));

        // Act
        IReadOnlyList<MixDetails> tomorrow = await HandleAsync();

        // Assert
        tomorrow.Select(m => m.Id).Should().Equal(today.Select(m => m.Id)).And.OnlyHaveUniqueItems();
        tomorrow[0].TrackIds.Should().NotIntersectWith(today[0].TrackIds);
    }

    [Fact]
    public async Task Handle_Should_ReturnSavedMixes()
    {
        // Arrange
        MixDetails[] saved = [new(Guid.NewGuid(), MixType.Daily, 1, CreateIds(10))];
        _userMixStore
            .Setup(x => x.GetAsync(_userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(saved);

        // Act
        IReadOnlyList<MixDetails> mixes = await HandleAsync();

        // Assert
        mixes.Should().Equal(saved);
        _playbackHistoryEntryReadService.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Handle_Should_NotSaveAnything_When_UserHasPlayedTooFewSongs()
    {
        // Arrange
        SetupPlayed(CreateIds(4));

        // Act
        IReadOnlyList<MixDetails> mixes = await HandleAsync();

        // Assert
        mixes.Should().BeEmpty();
        _userMixStore.Verify(
            x => x.SaveAsync(It.IsAny<UserId>(), It.IsAny<IReadOnlyList<MixDetails>>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task Handle_Should_ReturnFailure_When_NotLoggedIn()
    {
        // Arrange
        _currentUser.SetupGet(x => x.IsAuthenticated).Returns(false);

        // Act
        Result<MixList> result = await _handler.Handle(new ListMixesQuery(), CancellationToken.None);

        // Assert
        result.Errors.Should().ContainSingle(e => e == MixErrors.NotLoggedIn);
    }

    private async Task<IReadOnlyList<MixDetails>> HandleAsync()
    {
        Result<MixList> result = await _handler.Handle(new ListMixesQuery(), CancellationToken.None);
        result.IsSuccess.Should().BeTrue();

        return result.Value.Mixes;
    }

    private static Guid[] CreateIds(int count)
        => [.. Enumerable.Range(0, count).Select(_ => Guid.NewGuid())];

    private void SetupPlayed(IEnumerable<Guid> trackIds)
        => SetupPlays([.. trackIds.Select(id => new TrackPlaysSummary(id, 1, 1))]);

    private void SetupPlays(IReadOnlyList<TrackPlaysSummary> plays)
        => _playbackHistoryEntryReadService
            .Setup(x => x.ListMostPlayedTracksByUserAsync(
                _userId, It.IsAny<DateTimeOffset>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(plays);

    /// <summary>The songs share a genre, and only a mood with the others.</summary>
    private void SetupKind(Guid[] trackIds, Guid[] others)
    {
        foreach (Guid trackId in trackIds)
        {
            SetupSimilar(trackId,
            [
                .. trackIds.Where(id => id != trackId).Select(id => new SimilarTrackModuleDto(id, [Guid.NewGuid()], SameGenre)),
                .. others.Select(id => new SimilarTrackModuleDto(id, [Guid.NewGuid()], SameMood)),
            ]);
        }
    }

    private void SetupSimilar(Guid trackId, IReadOnlyList<SimilarTrackModuleDto> similar)
        => _catalogClient
            .Setup(x => x.FindSimilarTracksAsync(trackId, It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success(similar));
}
