using SpotifyClone.Shared.BuildingBlocks.Application.Errors;

namespace SpotifyClone.Ingestion.Application.Errors;

public static class ImportPreviewErrors
{
    public static readonly Error NotFound = CommonErrors.NotFound(
        "ImportPreview", "Preview");

    public static readonly Error NotOwned = new(
        "ImportPreview.NotOwned",
        "This preview was started by another user.");

    public static readonly Error UnsupportedUrl = new(
        "ImportPreview.UnsupportedUrl",
        "Only YouTube video and playlist links can be imported.");
}
