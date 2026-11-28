using System.Text.RegularExpressions;
using SpotifyClone.Ingestion.Domain.Aggregates.ImportBatches.Exceptions;
using SpotifyClone.Shared.BuildingBlocks.Domain.Primitives;

namespace SpotifyClone.Ingestion.Domain.Aggregates.ImportBatches.Enums;

/// <summary>Lifecycle of a whole import: queued after Save, running while the job works, awaiting publish when a song failed.</summary>
public sealed record ImportBatchStatus : ValueObject
{
    public static readonly ImportBatchStatus Queued = new("queued");
    public static readonly ImportBatchStatus Running = new("running");
    public static readonly ImportBatchStatus AwaitingPublish = new("awaiting_publish");
    public static readonly ImportBatchStatus Completed = new("completed");
    public static readonly ImportBatchStatus Cancelled = new("cancelled");

    public bool IsQueued => this == Queued;
    public bool IsRunning => this == Running;
    public bool IsAwaitingPublish => this == AwaitingPublish;
    public bool IsCompleted => this == Completed;
    public bool IsCancelled => this == Cancelled;

    public string Value { get; }

    private ImportBatchStatus(string value)
        => Value = value;

    public static ImportBatchStatus From(string value)
        => Regex.Replace(value.Trim().ToLowerInvariant(), @"[^0-9A-Za-z]", string.Empty) switch
        {
            "queued" => Queued,
            "running" => Running,
            "awaitingpublish" => AwaitingPublish,
            "completed" => Completed,
            "cancelled" => Cancelled,
            _ => throw new InvalidImportStatusDomainException($"Invalid ImportBatchStatus value: {value}")
        };
}
