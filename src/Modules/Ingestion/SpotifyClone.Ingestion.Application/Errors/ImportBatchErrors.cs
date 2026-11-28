using SpotifyClone.Shared.BuildingBlocks.Application.Errors;

namespace SpotifyClone.Ingestion.Application.Errors;

public static class ImportBatchErrors
{
    public static readonly Error NotFound = CommonErrors.NotFound(
        "ImportBatch", "Import");

    public static readonly Error AudioMissing = new(
        "ImportBatch.AudioMissing",
        "The downloaded audio file was deleted before it was handed to Streaming.");

    public static readonly Error CoverMissing = new(
        "ImportBatch.CoverMissing",
        "No cover image was prepared for the album.");

    public static readonly Error ConversionTimedOut = new(
        "ImportBatch.ConversionTimedOut",
        "Streaming didn't report back about the audio conversion in time.");

    public static readonly Error NotOwned = new(
        "ImportBatch.NotOwned",
        "This import was started by another user.");

    public static readonly Error InvalidBatch = new(
        "ImportBatch.Invalid",
        "The import is not valid.");

    public static readonly Error UnresolvedReference = new(
        "ImportBatch.UnresolvedReference",
        "Every artist and album must be chosen from the catalog or created before saving.");

    public static readonly Error LimitExceeded = new(
        "ImportBatch.LimitExceeded",
        "An import can contain at most 100 songs.");

    public static readonly Error InvalidStatus = new(
        "ImportBatch.InvalidStatus",
        "The import cannot do that in its current state.");

    public static readonly Error InvalidSource = new(
        "ImportBatch.InvalidSource",
        "A song's source is not supported.");

    public static readonly Error AlbumNotUsable = new(
        "ImportBatch.AlbumNotUsable",
        "One of the chosen albums cannot take new songs from you.");

    public static readonly Error CoverFailed = new(
        "ImportBatch.CoverFailed",
        "The album cover could not be downloaded.");

    public static readonly Error AlbumNotFound = CommonErrors.NotFound(
        "ImportBatch.Album", "Chosen album");
}
