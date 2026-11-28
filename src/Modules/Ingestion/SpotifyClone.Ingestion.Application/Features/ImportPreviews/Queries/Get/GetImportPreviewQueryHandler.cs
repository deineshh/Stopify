using SpotifyClone.Ingestion.Application.Abstractions.Services;
using SpotifyClone.Ingestion.Application.Errors;
using SpotifyClone.Ingestion.Application.Services;
using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Primitives;
using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Queries;
using SpotifyClone.Shared.BuildingBlocks.Application.Results;

namespace SpotifyClone.Ingestion.Application.Features.ImportPreviews.Queries.Get;

internal sealed class GetImportPreviewQueryHandler(
    IImportPreviewStore previewStore,
    ICurrentUser currentUser)
    : IQueryHandler<GetImportPreviewQuery, ImportPreviewDetails>
{
    private readonly IImportPreviewStore _previewStore = previewStore;
    private readonly ICurrentUser _currentUser = currentUser;

    public async Task<Result<ImportPreviewDetails>> Handle(
        GetImportPreviewQuery request,
        CancellationToken cancellationToken)
    {
        ImportPreviewDetails? preview = await _previewStore.GetAsync(request.PreviewId, cancellationToken);
        if (preview is null)
        {
            return Result.Failure<ImportPreviewDetails>(ImportPreviewErrors.NotFound);
        }

        if (!ImportBatchAccess.CanAccess(preview.RequestedBy, _currentUser))
        {
            return Result.Failure<ImportPreviewDetails>(ImportPreviewErrors.NotOwned);
        }

        return preview;
    }
}
