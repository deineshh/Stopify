namespace SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Services;

/// <summary>
/// Hangfire queue names. Each queue is served by its own server in the Api,
/// so heavy work (imports, ffmpeg) never delays the outbox processors.
/// </summary>
public static class BackgroundJobQueues
{
    public const string Default = "default";
    public const string Ingestion = "ingestion";
    public const string Media = "media";
}
