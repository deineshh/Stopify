using FluentAssertions;
using Moq;
using SpotifyClone.Catalog.Application.Abstractions.Data;
using SpotifyClone.Catalog.Application.Features.Lyrics.Queries;
using SpotifyClone.Catalog.Application.Features.Lyrics.Queries.ListByTracks;
using SpotifyClone.Shared.BuildingBlocks.Application.Results;
using SpotifyClone.Shared.Kernel.IDs;

namespace SpotifyClone.Catalog.Application.Tests.Features.Lyrics.Queries.ListByTracks;

public sealed class ListTrackLyricsQueryHandlerTests
{
    [Fact]
    public async Task Handle_Should_ReturnLyrics_And_AskForEveryTrackOnce()
    {
        // Arrange
        var first = Guid.NewGuid();
        var second = Guid.NewGuid();
        var lyrics = new TrackLyricsDetails(first, false, "Provider", [new("A line", null)]);

        var readService = new Mock<ITrackLyricsReadService>();
        readService
            .Setup(x => x.GetAllByTracksAsync(
                It.Is<IReadOnlyCollection<TrackId>>(ids => ids.Select(id => id.Value).SequenceEqual(new[] { first, second })),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([lyrics]);

        var handler = new ListTrackLyricsQueryHandler(readService.Object);

        // Act
        Result<IReadOnlyList<TrackLyricsDetails>> result = await handler.Handle(
            new ListTrackLyricsQuery([first, second, first]), CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Should().Equal(lyrics);
    }
}
