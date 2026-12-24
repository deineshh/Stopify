using FluentAssertions;
using SpotifyClone.Shared.Kernel.IDs;
using SpotifyClone.Streaming.Domain.Services;

namespace SpotifyClone.Streaming.Domain.Tests.Services;

public sealed class RadioMixerTests
{
    /// <summary>With the same number for every track, the one with the most weight comes first.</summary>
    private static readonly Func<double> SameForAll = () => 0.5;

    [Fact]
    public void Mix_Should_PreferSimilarThenPopularTracks()
    {
        // Arrange
        RadioCandidate different = Create(similarity: 0, plays: 1000);
        RadioCandidate similar = Create(similarity: 5);
        RadioCandidate similarAndPopular = Create(similarity: 5, plays: 20);

        // Act
        IReadOnlyList<TrackId> radio = RadioMixer.Mix([different, similar, similarAndPopular], 10, SameForAll);

        // Assert
        radio.Should().Equal(similarAndPopular.TrackId, similar.TrackId, different.TrackId);
    }

    [Fact]
    public void Mix_Should_PlayWhatWasJustHeardLast()
    {
        // Arrange
        RadioCandidate heard = Create(similarity: 9, plays: 50, isJustHeard: true);
        RadioCandidate other = Create(similarity: 0);

        // Act
        IReadOnlyList<TrackId> radio = RadioMixer.Mix([heard, other], 10, SameForAll);

        // Assert
        radio.Should().Equal(other.TrackId, heard.TrackId);
    }

    [Fact]
    public void Mix_Should_KeepSongsOfSameArtistApart()
    {
        // Arrange
        var artistId = Guid.NewGuid();
        RadioCandidate first = Create(similarity: 9, artistId: artistId);
        RadioCandidate second = Create(similarity: 8, artistId: artistId);
        RadioCandidate other = Create(similarity: 1);

        // Act
        IReadOnlyList<TrackId> radio = RadioMixer.Mix([first, second, other], 10, SameForAll);

        // Assert
        radio.Should().Equal(first.TrackId, other.TrackId, second.TrackId);
    }

    [Fact]
    public void Mix_Should_PlayEveryTrackOnce_UpToLength()
    {
        // Arrange
        RadioCandidate[] candidates = [.. Enumerable.Range(0, 80).Select(i => Create(similarity: i % 7, plays: i))];
        int seed = 0;

        // Act
        IReadOnlyList<TrackId> radio = RadioMixer.Mix(candidates, 50, () => seed++ * 0.618 % 1);

        // Assert
        radio.Should().HaveCount(50).And.OnlyHaveUniqueItems();
        radio.Should().BeSubsetOf(candidates.Select(c => c.TrackId));
    }

    [Fact]
    public void Mix_Should_ReturnNothing_When_ThereAreNoCandidates()
        => RadioMixer.Mix([], 50, SameForAll).Should().BeEmpty();

    private static RadioCandidate Create(
        int similarity, int plays = 0, bool isJustHeard = false, Guid? artistId = null)
        => new(TrackId.New(), artistId ?? Guid.NewGuid(), similarity, plays, isJustHeard);
}
