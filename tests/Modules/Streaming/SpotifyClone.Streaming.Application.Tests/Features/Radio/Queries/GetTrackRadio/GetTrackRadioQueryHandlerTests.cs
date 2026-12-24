using FluentAssertions;
using Moq;
using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Primitives;
using SpotifyClone.Shared.BuildingBlocks.Application.Errors;
using SpotifyClone.Shared.BuildingBlocks.Application.Results;
using SpotifyClone.Shared.Kernel.IDs;
using SpotifyClone.Shared.ModuleRequests.Catalog.Tracks;
using SpotifyClone.Streaming.Application.Abstractions;
using SpotifyClone.Streaming.Application.Abstractions.Clients;
using SpotifyClone.Streaming.Application.Abstractions.Data;
using SpotifyClone.Streaming.Application.Features.Radio.Queries;
using SpotifyClone.Streaming.Application.Features.Radio.Queries.GetTrackRadio;
using SpotifyClone.Streaming.Domain.Aggregates.PlaybackSessions;
using SpotifyClone.Streaming.Domain.Aggregates.PlaybackSessions.ValueObjects;
using SpotifyClone.Streaming.Domain.ValueObjects;

namespace SpotifyClone.Streaming.Application.Tests.Features.Radio.Queries.GetTrackRadio;

public sealed class GetTrackRadioQueryHandlerTests
{
    private readonly Guid _trackId = Guid.NewGuid();
    private readonly UserId _userId = UserId.New();

    private readonly Mock<ICatalogModuleStreamingClient> _catalogClient = new();
    private readonly Mock<IPlaybackHistoryEntryReadService> _playbackHistoryEntryReadService = new();
    private readonly Mock<IPlaybackSessionRepository> _playbackSessions = new();
    private readonly Mock<IStreamingUnitOfWork> _unit = new();
    private readonly Mock<ICurrentUser> _currentUser = new();

    private readonly GetTrackRadioQueryHandler _handler;

    public GetTrackRadioQueryHandlerTests()
    {
        _handler = new GetTrackRadioQueryHandler(
            _catalogClient.Object,
            _playbackHistoryEntryReadService.Object,
            _unit.Object,
            _currentUser.Object);

        _unit.SetupGet(x => x.PlaybackSessions).Returns(_playbackSessions.Object);
        _playbackHistoryEntryReadService
            .Setup(x => x.ListMostPlayedTracksAsync(
                It.IsAny<IReadOnlyCollection<TrackId>>(), It.IsAny<DateTimeOffset>(), It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);
    }

    [Fact]
    public async Task Handle_Should_PlayWhatUserHasJustHeardLast()
    {
        // Arrange
        Guid[] similar = [.. Enumerable.Range(0, 6).Select(_ => Guid.NewGuid())];
        Guid[] heard = similar[..2];
        SetupSimilar(similar);

        var session = PlaybackSession.Create(
            PlaybackSessionId.New(), _userId, null, DeviceId.New(), PlaybackContext.Album(Guid.NewGuid()),
            DateTimeOffset.UtcNow, [.. heard.Select(TrackId.From)]);
        _currentUser.SetupGet(x => x.IsAuthenticated).Returns(true);
        _currentUser.SetupGet(x => x.Id).Returns(_userId.Value);
        _playbackSessions
            .Setup(x => x.GetByUserIdAsync(_userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(session);

        // Act
        Result<RadioTrackIdList> result = await _handler.Handle(new GetTrackRadioQuery(_trackId), CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.TrackIds.Should().BeEquivalentTo(similar);
        result.Value.TrackIds.TakeLast(2).Should().BeEquivalentTo(heard);
    }

    [Fact]
    public async Task Handle_Should_WorkForGuests()
    {
        // Arrange
        Guid[] similar = [Guid.NewGuid(), Guid.NewGuid()];
        SetupSimilar(similar);

        // Act
        Result<RadioTrackIdList> result = await _handler.Handle(new GetTrackRadioQuery(_trackId), CancellationToken.None);

        // Assert
        result.Value.TrackIds.Should().BeEquivalentTo(similar);
        _playbackSessions.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Handle_Should_ReturnFailure_When_CatalogDoes()
    {
        // Arrange
        Error error = CommonErrors.NotFound("Track", "Track");
        _catalogClient
            .Setup(x => x.FindSimilarTracksAsync(_trackId, It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Failure<IReadOnlyList<SimilarTrackModuleDto>>(error));

        // Act
        Result<RadioTrackIdList> result = await _handler.Handle(new GetTrackRadioQuery(_trackId), CancellationToken.None);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Errors.Should().ContainSingle(e => e == error);
    }

    private void SetupSimilar(IEnumerable<Guid> trackIds)
        => _catalogClient
            .Setup(x => x.FindSimilarTracksAsync(_trackId, It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success<IReadOnlyList<SimilarTrackModuleDto>>(
                [.. trackIds.Select(id => new SimilarTrackModuleDto(id, [Guid.NewGuid()], 1))]));
}
