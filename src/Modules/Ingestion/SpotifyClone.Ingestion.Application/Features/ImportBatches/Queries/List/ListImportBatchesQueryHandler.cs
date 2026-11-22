using SpotifyClone.Ingestion.Application.Abstractions.Data;
using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Primitives;
using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Queries;
using SpotifyClone.Shared.BuildingBlocks.Application.Auth;
using SpotifyClone.Shared.BuildingBlocks.Application.Pagination;
using SpotifyClone.Shared.BuildingBlocks.Application.Results;

namespace SpotifyClone.Ingestion.Application.Features.ImportBatches.Queries.List;

internal sealed class ListImportBatchesQueryHandler(
    IImportBatchReadService readService,
    ICurrentUser currentUser)
    : IQueryHandler<ListImportBatchesQuery, ImportBatchList>
{
    private readonly IImportBatchReadService _readService = readService;
    private readonly ICurrentUser _currentUser = currentUser;

    public async Task<Result<ImportBatchList>> Handle(
        ListImportBatchesQuery request,
        CancellationToken cancellationToken)
    {
        // Everyone sees their own imports; admins may look at anyone's.
        ImportBatchFilterParams filters = _currentUser.IsInRole(UserRoles.Admin)
            ? request.Filters
            : request.Filters with { RequestedBy = _currentUser.Id };

        PagedList<ImportBatchSummary> batches = await _readService.ListAsync(
            filters,
            request.Pagination,
            cancellationToken);

        return new ImportBatchList(batches);
    }
}
