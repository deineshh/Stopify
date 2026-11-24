using System.Text.RegularExpressions;
using SpotifyClone.Ingestion.Domain.Aggregates.ImportBatches.Exceptions;
using SpotifyClone.Shared.BuildingBlocks.Domain.Primitives;

namespace SpotifyClone.Ingestion.Domain.Aggregates.ImportBatches.Enums;

/// <summary>Where in the import a song failed, so the user knows what went wrong and whether a retry can help.</summary>
public sealed record ImportFailureStage : ValueObject
{
    public static readonly ImportFailureStage Download = new("download");
    public static readonly ImportFailureStage Artist = new("artist");
    public static readonly ImportFailureStage Album = new("album");
    public static readonly ImportFailureStage Track = new("track");
    public static readonly ImportFailureStage AudioUpload = new("audio_upload");
    public static readonly ImportFailureStage AudioLink = new("audio_link");
    public static readonly ImportFailureStage Conversion = new("conversion");
    public static readonly ImportFailureStage Unexpected = new("unexpected");

    public string Value { get; }

    private ImportFailureStage(string value)
        => Value = value;

    public static ImportFailureStage From(string value)
        => Regex.Replace(value.Trim().ToLowerInvariant(), @"[^0-9A-Za-z]", string.Empty) switch
        {
            "download" => Download,
            "artist" => Artist,
            "album" => Album,
            "track" => Track,
            "audioupload" => AudioUpload,
            "audiolink" => AudioLink,
            "conversion" => Conversion,
            "unexpected" => Unexpected,
            _ => throw new InvalidImportStatusDomainException($"Invalid ImportFailureStage value: {value}")
        };
}
