using FluentAssertions;
using SpotifyClone.Streaming.Application.Features.Playback.Commands.RecordOfflinePlays;
using SpotifyClone.Streaming.Domain.ValueObjects;

namespace SpotifyClone.Streaming.Application.Tests.Features.Playback.Commands.RecordOfflinePlays;

public sealed class RecordOfflinePlaysCommandValidatorTests
{
    private readonly RecordOfflinePlaysCommandValidator _validator = new();

    [Theory]
    [InlineData(PlaybackContext.AlbumType, true, true)]
    [InlineData(PlaybackContext.PlaylistType, false, false)]
    [InlineData("unknown", true, false)]
    [InlineData("", true, false)]
    public void Validate_Should_CheckContext(string contextType, bool hasId, bool isValid)
        => Validate(CreatePlay(contextType, hasId ? Guid.NewGuid() : null)).Should().Be(isValid);

    [Theory]
    [InlineData(0, false)]
    [InlineData(500, true)]
    [InlineData(501, false)]
    public void Validate_Should_LimitPlays(int count, bool isValid)
        => Validate([.. Enumerable.Range(0, count).Select(_ => CreatePlay(PlaybackContext.AlbumType, Guid.NewGuid()))])
            .Should().Be(isValid);

    private static OfflinePlay CreatePlay(string contextType, Guid? contextId)
        => new(Guid.NewGuid(), Guid.NewGuid(), contextType, contextId, DateTimeOffset.UtcNow);

    private bool Validate(params OfflinePlay[] plays)
        => _validator.Validate(new RecordOfflinePlaysCommand(plays)).IsValid;
}
