using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Queries;

namespace SpotifyClone.Ingestion.Application.Features.ImportBatches.Queries.ResolveReferences;

public sealed record ResolveImportReferencesQuery(
    IReadOnlyList<string> ArtistNames,
    IReadOnlyList<string> AlbumTitles)
    : IQuery<ImportReferenceResolutions>;
