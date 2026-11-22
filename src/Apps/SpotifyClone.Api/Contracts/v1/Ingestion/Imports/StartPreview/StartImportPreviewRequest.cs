namespace SpotifyClone.Api.Contracts.v1.Ingestion.Imports.StartPreview;

public sealed record StartImportPreviewRequest
{
    /// <summary>YouTube video or playlist links, one per line of the form.</summary>
    public required IReadOnlyList<string> Urls { get; init; }
}
