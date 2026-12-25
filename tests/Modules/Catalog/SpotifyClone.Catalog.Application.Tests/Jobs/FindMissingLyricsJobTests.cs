using MediatR;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using SpotifyClone.Catalog.Application.Abstractions.Data;
using SpotifyClone.Catalog.Application.Errors;
using SpotifyClone.Catalog.Application.Features.Lyrics.Commands.Find;
using SpotifyClone.Catalog.Application.Jobs;
using SpotifyClone.Shared.BuildingBlocks.Application.Results;

namespace SpotifyClone.Catalog.Application.Tests.Jobs;

public sealed class FindMissingLyricsJobTests
{
    private readonly Mock<ITrackLyricsReadService> _readService = new();
    private readonly Mock<ISender> _sender = new();

    private readonly Guid _first = Guid.NewGuid();
    private readonly Guid _second = Guid.NewGuid();

    private readonly FindMissingLyricsJob _job;

    public FindMissingLyricsJobTests()
    {
        _readService
            .Setup(x => x.ListTracksToSearchAsync(It.IsAny<int>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([_first, _second]);

        _job = new FindMissingLyricsJob(
            _readService.Object,
            _sender.Object,
            NullLogger<FindMissingLyricsJob>.Instance);
    }

    [Fact]
    public async Task ProcessAsync_Should_SearchForEveryTrack()
    {
        // Arrange
        Setup(_first, new FindTrackLyricsCommandResult(LyricsSearchOutcome.NotFound));
        Setup(_second, new FindTrackLyricsCommandResult(LyricsSearchOutcome.Found));

        // Act
        await _job.ProcessAsync();

        // Assert
        VerifySearched(_first, Times.Once());
        VerifySearched(_second, Times.Once());
    }

    [Fact]
    public async Task ProcessAsync_Should_GoOn_When_OneTrackFails()
    {
        // Arrange
        Setup(_first, Result.Failure<FindTrackLyricsCommandResult>(TrackErrors.NotFound));
        Setup(_second, new FindTrackLyricsCommandResult(LyricsSearchOutcome.Found));

        // Act
        await _job.ProcessAsync();

        // Assert
        VerifySearched(_second, Times.Once());
    }

    [Fact]
    public async Task ProcessAsync_Should_LeaveTheOthersForLater_When_ProviderIsUnavailable()
    {
        // Arrange
        Setup(_first, new FindTrackLyricsCommandResult(LyricsSearchOutcome.ProviderUnavailable));

        // Act
        await _job.ProcessAsync();

        // Assert
        VerifySearched(_second, Times.Never());
    }

    private void Setup(Guid trackId, Result<FindTrackLyricsCommandResult> result)
        => _sender
            .Setup(x => x.Send(new FindTrackLyricsCommand(trackId), It.IsAny<CancellationToken>()))
            .ReturnsAsync(result);

    private void VerifySearched(Guid trackId, Times times)
        => _sender.Verify(
            x => x.Send(new FindTrackLyricsCommand(trackId), It.IsAny<CancellationToken>()),
            times);
}
