using FluentAssertions;
using SpotifyClone.Catalog.Domain.Aggregates.Lyrics;
using SpotifyClone.Shared.Kernel.IDs;

namespace SpotifyClone.Catalog.Domain.Tests.Aggregates.Lyrics;

public sealed class LyricsSearchTests
{
    private static readonly TimeSpan _tolerance = TimeSpan.FromSeconds(10);

    private readonly LyricsSearch _search = LyricsSearch.Create(TrackId.New());

    [Fact]
    public void Create_Should_AllowFirstAttemptRightAway()
    {
        // Assert
        _search.Attempts.Should().Be(0);
        _search.NextAttemptAt.Should().BeCloseTo(DateTimeOffset.UtcNow, _tolerance);
    }

    [Fact]
    public void Create_Should_ThrowException_When_TrackIdIsNull()
    {
        // Act
        Action act = () => LyricsSearch.Create(null!);

        // Assert
        act.Should().Throw<ArgumentNullException>();
    }

    [Theory]
    [InlineData(1, 1)]
    [InlineData(2, 7)]
    [InlineData(3, 30)]
    [InlineData(4, 30)]
    public void MarkAsNotFound_Should_WaitLonger_EveryTime(int times, int expectedDays)
    {
        // Act
        for (int i = 0; i < times; i++)
        {
            _search.MarkAsNotFound();
        }

        // Assert
        _search.Attempts.Should().Be(times);
        _search.NextAttemptAt.Should().BeCloseTo(DateTimeOffset.UtcNow.AddDays(expectedDays), _tolerance);
    }

    [Fact]
    public void Postpone_Should_WaitAnHour_And_NotCountAsAttempt()
    {
        // Act
        _search.Postpone();

        // Assert
        _search.Attempts.Should().Be(0);
        _search.NextAttemptAt.Should().BeCloseTo(DateTimeOffset.UtcNow.AddHours(1), _tolerance);
    }

    [Fact]
    public void Stop_Should_LeaveNoNextAttempt()
    {
        // Act
        _search.Stop();

        // Assert
        _search.NextAttemptAt.Should().BeNull();
    }

    [Fact]
    public void Restart_Should_StartOver()
    {
        // Arrange
        _search.MarkAsNotFound();

        // Act
        _search.Restart();

        // Assert
        _search.Attempts.Should().Be(0);
        _search.NextAttemptAt.Should().BeCloseTo(DateTimeOffset.UtcNow, _tolerance);
    }

    [Fact]
    public void Restart_Should_DoNothing_When_SearchWasStopped()
    {
        // Arrange
        _search.Stop();

        // Act
        _search.Restart();

        // Assert
        _search.NextAttemptAt.Should().BeNull();
    }
}
