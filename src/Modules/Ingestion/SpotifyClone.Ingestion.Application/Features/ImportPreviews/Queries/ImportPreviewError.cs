namespace SpotifyClone.Ingestion.Application.Features.ImportPreviews.Queries;

public sealed record ImportPreviewError(
    string Url,
    string Message);
