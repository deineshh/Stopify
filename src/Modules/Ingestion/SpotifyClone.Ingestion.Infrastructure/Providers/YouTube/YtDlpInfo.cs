using System.Text.Json.Serialization;

namespace SpotifyClone.Ingestion.Infrastructure.Providers.YouTube;

/// <summary>The parts of yt-dlp's JSON output (--dump-single-json) the import uses.</summary>
internal sealed record YtDlpInfo
{
    [JsonPropertyName("_type")]
    public string? Type { get; init; }

    [JsonPropertyName("id")]
    public string? Id { get; init; }

    [JsonPropertyName("title")]
    public string? Title { get; init; }

    [JsonPropertyName("webpage_url")]
    public string? WebpageUrl { get; init; }

    [JsonPropertyName("url")]
    public string? Url { get; init; }

    [JsonPropertyName("track")]
    public string? Track { get; init; }

    [JsonPropertyName("artist")]
    public string? Artist { get; init; }

    [JsonPropertyName("artists")]
    public IReadOnlyList<string>? Artists { get; init; }

    [JsonPropertyName("album")]
    public string? Album { get; init; }

    [JsonPropertyName("release_date")]
    public string? ReleaseDate { get; init; }

    [JsonPropertyName("release_year")]
    public int? ReleaseYear { get; init; }

    [JsonPropertyName("upload_date")]
    public string? UploadDate { get; init; }

    [JsonPropertyName("channel")]
    public string? Channel { get; init; }

    [JsonPropertyName("uploader")]
    public string? Uploader { get; init; }

    [JsonPropertyName("duration")]
    public double? Duration { get; init; }

    [JsonPropertyName("thumbnail")]
    public string? Thumbnail { get; init; }

    [JsonPropertyName("thumbnails")]
    public IReadOnlyList<YtDlpThumbnail>? Thumbnails { get; init; }

    [JsonPropertyName("entries")]
    public IReadOnlyList<YtDlpInfo>? Entries { get; init; }
}

internal sealed record YtDlpThumbnail
{
    [JsonPropertyName("url")]
    public string? Url { get; init; }

    [JsonPropertyName("width")]
    public int? Width { get; init; }

    [JsonPropertyName("height")]
    public int? Height { get; init; }
}
