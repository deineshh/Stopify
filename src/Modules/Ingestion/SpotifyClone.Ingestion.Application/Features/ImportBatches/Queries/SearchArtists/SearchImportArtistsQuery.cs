using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Queries;

namespace SpotifyClone.Ingestion.Application.Features.ImportBatches.Queries.SearchArtists;

public sealed record SearchImportArtistsQuery(
    string Query)
    : IQuery<IReadOnlyList<ImportArtistOption>>;
