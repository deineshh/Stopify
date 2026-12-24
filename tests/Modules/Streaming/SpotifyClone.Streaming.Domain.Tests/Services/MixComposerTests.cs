using FluentAssertions;
using SpotifyClone.Shared.Kernel.IDs;
using SpotifyClone.Streaming.Domain.Services;

namespace SpotifyClone.Streaming.Domain.Tests.Services;

public sealed class MixComposerTests
{
    /// <summary>With the same number for every track, the one with the most weight comes first.</summary>
    private static readonly Func<double> SameForAll = () => 0.5;

    [Fact]
    public void Compose_Should_GiveHalfToSongsUserHasNotHeard()
    {
        // Arrange
        List<RadioCandidate> favorites = CreateMany(20, plays: 50);
        List<RadioCandidate> discoveries = CreateMany(20);

        // Act
        IReadOnlyList<TrackId> mix = MixComposer.Compose(favorites, discoveries, 10, SameForAll);

        // Assert
        mix.Should().HaveCount(10).And.OnlyHaveUniqueItems();
        mix.Intersect(favorites.Select(c => c.TrackId)).Should().HaveCount(5);
        mix.Intersect(discoveries.Select(c => c.TrackId)).Should().HaveCount(5);
    }

    [Theory]
    [InlineData(3, 20, 3, 7)]
    [InlineData(20, 2, 8, 2)]
    [InlineData(3, 4, 3, 4)]
    public void Compose_Should_FillUp_When_ThereAreTooFewOfOneKind(
        int favoriteCount, int discoveryCount, int expectedFavorites, int expectedDiscoveries)
    {
        // Arrange
        List<RadioCandidate> favorites = CreateMany(favoriteCount, plays: 50);
        List<RadioCandidate> discoveries = CreateMany(discoveryCount);

        // Act
        IReadOnlyList<TrackId> mix = MixComposer.Compose(favorites, discoveries, 10, SameForAll);

        // Assert
        mix.Should().OnlyHaveUniqueItems();
        mix.Intersect(favorites.Select(c => c.TrackId)).Should().HaveCount(expectedFavorites);
        mix.Intersect(discoveries.Select(c => c.TrackId)).Should().HaveCount(expectedDiscoveries);
    }

    private static List<RadioCandidate> CreateMany(int count, int plays = 0)
        => [.. Enumerable.Range(0, count).Select(_ => new RadioCandidate(
            TrackId.From(Guid.NewGuid()), Guid.NewGuid(), 3, plays, IsJustHeard: false))];
}
