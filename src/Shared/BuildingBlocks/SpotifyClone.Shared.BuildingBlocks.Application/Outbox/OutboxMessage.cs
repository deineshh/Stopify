using System.Text.Json;
using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Primitives;
using SpotifyClone.Shared.BuildingBlocks.Application.Services;

namespace SpotifyClone.Shared.BuildingBlocks.Application.Outbox;

public sealed class OutboxMessage(
    string type,
    string content)
{
    /// <summary>The waits after each failed attempt. When they run out, the message is given up on.</summary>
    private static readonly TimeSpan[] _retryDelays =
        [
            TimeSpan.FromSeconds(10),
            TimeSpan.FromMinutes(1),
            TimeSpan.FromMinutes(5),
            TimeSpan.FromMinutes(30),
            TimeSpan.FromHours(2),
        ];

    public Guid Id { get; init; } = Guid.NewGuid();
    public string Type { get; init; } = type;
    public string Content { get; init; } = content;
    public DateTimeOffset OccurredOn { get; init; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? ProcessedOn { get; private set; }

    /// <summary>Why the last attempt failed.</summary>
    public string? Error { get; private set; }

    public int FailedAttempts { get; private set; }

    /// <summary>When a failed message is tried again; null once it's given up on.</summary>
    public DateTimeOffset? RetryOn { get; private set; }

    public static OutboxMessage FromIntegrationEvent(IntegrationEvent integrationEvent)
        => new OutboxMessage(
            IntegrationEventTypeRegistry.GetKeyForType(integrationEvent.GetType()),
            JsonSerializer.Serialize(
            integrationEvent,
            integrationEvent.GetType()));

    public void MarkAsProcessed()
    {
        ProcessedOn = DateTimeOffset.UtcNow;
        Error = null;
        RetryOn = null;
    }

    public void MarkAsFailed(string error)
    {
        Error = error;
        RetryOn = FailedAttempts < _retryDelays.Length
            ? DateTimeOffset.UtcNow + _retryDelays[FailedAttempts]
            : null;
        FailedAttempts++;
    }
}
