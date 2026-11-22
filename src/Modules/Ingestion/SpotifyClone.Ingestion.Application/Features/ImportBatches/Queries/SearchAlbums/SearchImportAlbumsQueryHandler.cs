using SpotifyClone.Ingestion.Application.Services;
using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Queries;
using SpotifyClone.Shared.BuildingBlocks.Application.Results;

namespace SpotifyClone.Ingestion.Application.Features.ImportBatches.Queries.SearchAlbums;

internal sealed class SearchImportAlbumsQueryHandler(
    ImportReferenceResolver resolver)
    : IQueryHandler<SearchImportAlbumsQuery, IReadOnlyList<ImportAlbumOption>>
{
    private readonly ImportReferenceResolver _resolver = resolver;

    public async Task<Result<IReadOnlyList<ImportAlbumOption>>> Handle(
        SearchImportAlbumsQuery request,
        CancellationToken cancellationToken)
        => Result.Success(await _resolver.SearchAlbumsAsync(request.Query, cancellationToken));
}
