using System.Text.RegularExpressions;
using SpotifyClone.Ingestion.Domain.Aggregates.ImportBatches.Exceptions;
using SpotifyClone.Shared.BuildingBlocks.Domain.Primitives;

namespace SpotifyClone.Ingestion.Domain.Aggregates.ImportBatches.Enums;

/// <summary>Lifecycle of one album: ready once it exists in Catalog with a cover, then published, or left unpublished when a song failed.</summary>
public sealed record AlbumImportStatus : ValueObject
{
    public static readonly AlbumImportStatus Pending = new("pending");
    public static readonly AlbumImportStatus Ready = new("ready");
    public static readonly AlbumImportStatus Published = new("published");
    public static readonly AlbumImportStatus LeftUnpublished = new("left_unpublished");
    public static readonly AlbumImportStatus PublishFailed = new("publish_failed");
    public static readonly AlbumImportStatus Skipped = new("skipped");

    public bool IsPending => this == Pending;
    public bool IsReady => this == Ready;
    public bool IsPublished => this == Published;
    public bool IsLeftUnpublished => this == LeftUnpublished;
    public bool IsPublishFailed => this == PublishFailed;
    public bool IsSkipped => this == Skipped;

    public string Value { get; }

    private AlbumImportStatus(string value)
        => Value = value;

    public static AlbumImportStatus From(string value)
        => Regex.Replace(value.Trim().ToLowerInvariant(), @"[^0-9A-Za-z]", string.Empty) switch
        {
            "pending" => Pending,
            "ready" => Ready,
            "published" => Published,
            "leftunpublished" => LeftUnpublished,
            "publishfailed" => PublishFailed,
            "skipped" => Skipped,
            _ => throw new InvalidImportStatusDomainException($"Invalid AlbumImportStatus value: {value}")
        };
}
