using SpotifyClone.Ingestion.Application.Services;
using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Queries;
using SpotifyClone.Shared.BuildingBlocks.Application.Results;

namespace SpotifyClone.Ingestion.Application.Features.ImportBatches.Queries.SearchArtists;

internal sealed class SearchImportArtistsQueryHandler(
    ImportReferenceResolver resolver)
    : IQueryHandler<SearchImportArtistsQuery, IReadOnlyList<ImportArtistOption>>
{
    private readonly ImportReferenceResolver _resolver = resolver;

    public async Task<Result<IReadOnlyList<ImportArtistOption>>> Handle(
        SearchImportArtistsQuery request,
        CancellationToken cancellationToken)
        => Result.Success(await _resolver.SearchArtistsAsync(request.Query, cancellationToken));
}
