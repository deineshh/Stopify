using System.Text.RegularExpressions;
using SpotifyClone.Ingestion.Domain.Aggregates.ImportBatches.Exceptions;
using SpotifyClone.Shared.BuildingBlocks.Domain.Primitives;

namespace SpotifyClone.Ingestion.Domain.Aggregates.ImportBatches.Enums;

/// <summary>Lifecycle of one song: downloaded, track created in Catalog, converting in Streaming, then ready or failed.</summary>
public sealed record ImportItemStatus : ValueObject
{
    public static readonly ImportItemStatus Queued = new("queued");
    public static readonly ImportItemStatus Downloaded = new("downloaded");
    public static readonly ImportItemStatus TrackCreated = new("track_created");
    public static readonly ImportItemStatus Converting = new("converting");
    public static readonly ImportItemStatus Ready = new("ready");
    public static readonly ImportItemStatus Failed = new("failed");
    public static readonly ImportItemStatus Skipped = new("skipped");

    public bool IsQueued => this == Queued;
    public bool IsDownloaded => this == Downloaded;
    public bool IsTrackCreated => this == TrackCreated;
    public bool IsConverting => this == Converting;
    public bool IsReady => this == Ready;
    public bool IsFailed => this == Failed;
    public bool IsSkipped => this == Skipped;

    public string Value { get; }

    private ImportItemStatus(string value)
        => Value = value;

    public static ImportItemStatus From(string value)
        => Regex.Replace(value.Trim().ToLowerInvariant(), @"[^0-9A-Za-z]", string.Empty) switch
        {
            "queued" => Queued,
            "downloaded" => Downloaded,
            "trackcreated" => TrackCreated,
            "converting" => Converting,
            "ready" => Ready,
            "failed" => Failed,
            "skipped" => Skipped,
            _ => throw new InvalidImportStatusDomainException($"Invalid ImportItemStatus value: {value}")
        };
}
