namespace SpotifyClone.Ingestion.Infrastructure.Configuration;

public sealed record IngestionOptions
{
    public const string SectionName = "Ingestion";

    /// <summary>yt-dlp executable; installed in the Api image.</summary>
    public string YtDlpPath { get; init; } = "yt-dlp";

    /// <summary>ffmpeg executable, used to crop video thumbnails into square covers.</summary>
    public string FfmpegPath { get; init; } = "ffmpeg";

    /// <summary>Optional cookies file for yt-dlp, for when YouTube asks to confirm you are not a bot.</summary>
    public string? CookiesPath { get; init; }

    /// <summary>Scratch folder for downloads, one subfolder per import.</summary>
    public string TempPath { get; init; } = "/app/wwwroot/temp/ingestion";

    public int MaxFileSizeMb { get; init; } = 200;

    public int SocketTimeoutSeconds { get; init; } = 30;

    public int ProcessTimeoutMinutes { get; init; } = 15;
}
