using SpotifyClone.Ingestion.Application.Services;
using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Queries;
using SpotifyClone.Shared.BuildingBlocks.Application.Results;

namespace SpotifyClone.Ingestion.Application.Features.ImportBatches.Queries.ResolveReferences;

internal sealed class ResolveImportReferencesQueryHandler(
    ImportReferenceResolver resolver)
    : IQueryHandler<ResolveImportReferencesQuery, ImportReferenceResolutions>
{
    private readonly ImportReferenceResolver _resolver = resolver;

    public async Task<Result<ImportReferenceResolutions>> Handle(
        ResolveImportReferencesQuery request,
        CancellationToken cancellationToken)
        => await _resolver.ResolveAsync(request.ArtistNames, request.AlbumTitles, cancellationToken);
}
