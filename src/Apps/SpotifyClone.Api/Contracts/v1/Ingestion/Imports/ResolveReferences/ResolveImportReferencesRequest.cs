namespace SpotifyClone.Api.Contracts.v1.Ingestion.Imports.ResolveReferences;

public sealed record ResolveImportReferencesRequest
{
    public required IReadOnlyList<string> ArtistNames { get; init; }
    public required IReadOnlyList<string> AlbumTitles { get; init; }
}
