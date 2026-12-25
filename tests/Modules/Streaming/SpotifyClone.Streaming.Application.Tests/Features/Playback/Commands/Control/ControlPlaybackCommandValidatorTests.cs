using FluentAssertions;
using SpotifyClone.Streaming.Application.Abstractions.Services.Models;
using SpotifyClone.Streaming.Application.Features.Playback.Commands.Control;
using SpotifyClone.Streaming.Domain.ValueObjects;

namespace SpotifyClone.Streaming.Application.Tests.Features.Playback.Commands.Control;

public sealed class ControlPlaybackCommandValidatorTests
{
    private readonly ControlPlaybackCommandValidator _validator = new();

    [Theory]
    [InlineData("pause", null, true)]
    [InlineData("seek", 1500, true)]
    [InlineData("seek", null, false)]
    [InlineData("seek", -1, false)]
    [InlineData("volume", 100, true)]
    [InlineData("volume", 101, false)]
    [InlineData("volume", null, false)]
    [InlineData("explode", null, false)]
    [InlineData("play", null, false)]
    public void Validate_Should_CheckWhatActionNeeds(string action, int? value, bool isValid)
        => Validate(new PlaybackControl(action, value, null, null)).Should().Be(isValid);

    [Theory]
    [InlineData(PlaybackContext.AlbumType, true, true)]
    [InlineData(PlaybackContext.AlbumType, false, false)]
    [InlineData(PlaybackContext.SearchType, false, true)]
    [InlineData("unknown", true, false)]
    public void Validate_Should_CheckWhatToPlay(string contextType, bool hasId, bool isValid)
        => Validate(new PlaybackControl(
            PlaybackControlActions.Play, null, null,
            new PlaybackControlTarget(contextType, hasId ? Guid.NewGuid() : null, null, null)))
            .Should().Be(isValid);

    private bool Validate(PlaybackControl control)
        => _validator.Validate(new ControlPlaybackCommand(Guid.NewGuid(), control)).IsValid;
}
