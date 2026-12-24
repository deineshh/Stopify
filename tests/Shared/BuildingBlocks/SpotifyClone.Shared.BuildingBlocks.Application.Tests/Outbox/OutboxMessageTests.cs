using FluentAssertions;
using SpotifyClone.Shared.BuildingBlocks.Application.Outbox;

namespace SpotifyClone.Shared.BuildingBlocks.Application.Tests.Outbox;

public sealed class OutboxMessageTests
{
    private readonly OutboxMessage _message = new("type", "{}");

    [Fact]
    public void MarkAsFailed_Should_WaitLongerAfterEachAttempt()
    {
        // Act
        _message.MarkAsFailed("first");
        DateTimeOffset? firstRetry = _message.RetryOn;
        _message.MarkAsFailed("second");

        // Assert
        _message.FailedAttempts.Should().Be(2);
        _message.Error.Should().Be("second");
        firstRetry.Should().BeCloseTo(DateTimeOffset.UtcNow.AddSeconds(10), TimeSpan.FromSeconds(5));
        _message.RetryOn.Should().BeCloseTo(DateTimeOffset.UtcNow.AddMinutes(1), TimeSpan.FromSeconds(5));
    }

    [Fact]
    public void MarkAsFailed_Should_GiveUp_When_AttemptsRunOut()
    {
        // Act
        for (int attempt = 0; attempt < 6; attempt++)
        {
            _message.RetryOn.HasValue.Should().Be(attempt > 0);
            _message.MarkAsFailed("error");
        }

        // Assert
        _message.RetryOn.Should().BeNull();
        _message.ProcessedOn.Should().BeNull();
    }

    [Fact]
    public void MarkAsProcessed_Should_ForgetError()
    {
        // Arrange
        _message.MarkAsFailed("error");

        // Act
        _message.MarkAsProcessed();

        // Assert
        _message.ProcessedOn.Should().NotBeNull();
        _message.Error.Should().BeNull();
        _message.RetryOn.Should().BeNull();
    }
}
