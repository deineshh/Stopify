namespace SpotifyClone.Api.Contracts.v1.Ingestion.Imports.Lookup;

public sealed record SearchImportOptionsRequest
{
    public required string Query { get; init; }
}
