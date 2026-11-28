using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Queries;

namespace SpotifyClone.Ingestion.Application.Features.ImportBatches.Queries.SearchAlbums;

public sealed record SearchImportAlbumsQuery(
    string Query)
    : IQuery<IReadOnlyList<ImportAlbumOption>>;
