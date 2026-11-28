using Microsoft.EntityFrameworkCore;
using SpotifyClone.Ingestion.Application.Abstractions.Data;
using SpotifyClone.Ingestion.Application.Features.ImportBatches.Queries;
using SpotifyClone.Ingestion.Domain.Aggregates.ImportBatches;
using SpotifyClone.Ingestion.Domain.Aggregates.ImportBatches.Enums;
using SpotifyClone.Ingestion.Domain.Aggregates.ImportBatches.ValueObjects;
using SpotifyClone.Ingestion.Infrastructure.Persistence.Database;
using SpotifyClone.Shared.BuildingBlocks.Application.Pagination;
using SpotifyClone.Shared.BuildingBlocks.Infrastructure.Persistence.Extensions;
using SpotifyClone.Shared.Kernel.IDs;

namespace SpotifyClone.Ingestion.Infrastructure.Persistence.Queries;

internal sealed class ImportBatchEfCoreReadService(
    IngestionAppDbContext context)
    : IImportBatchReadService
{
    private readonly IngestionAppDbContext _context = context;

    public async Task<ImportBatchDetails?> GetDetailsAsync(
        ImportBatchId id,
        CancellationToken cancellationToken = default)
    {
        ImportBatch? batch = await WithChildren()
            .SingleOrDefaultAsync(b => b.Id == id, cancellationToken);

        return batch is null ? null : ToDetails(batch);
    }

    public async Task<PagedList<ImportBatchSummary>> ListAsync(
        ImportBatchFilterParams filters,
        PaginationParams pagination,
        CancellationToken cancellationToken = default)
    {
        IQueryable<ImportBatch> query = WithChildren();

        if (filters.RequestedBy is Guid requestedBy)
        {
            var userId = UserId.From(requestedBy);
            query = query.Where(b => b.RequestedBy == userId);
        }

        if (filters.Status is not null)
        {
            var status = ImportBatchStatus.From(filters.Status);
            query = query.Where(b => b.Status == status);
        }

        PagedList<ImportBatch> page = await query
            .OrderByDescending(b => b.CreatedAtUtc)
            .ToPagedListAsync(pagination, cancellationToken);

        return new PagedList<ImportBatchSummary>(
            page.Items.Select(ToSummary),
            page.TotalCount,
            page.Page,
            page.PageSize);
    }

    public async Task<IReadOnlyList<PreviousImport>> FindPreviousImportsAsync(
        string provider,
        IReadOnlyCollection<string> externalIds,
        CancellationToken cancellationToken = default)
    {
        if (externalIds.Count == 0)
        {
            return [];
        }

        var found = await _context.ImportItems
            .AsNoTracking()
            .Where(i => i.Source.Provider == provider &&
                externalIds.Contains(i.Source.ExternalId) &&
                i.Status == ImportItemStatus.Ready)
            .Select(i => new
            {
                i.Source.ExternalId,
                BatchId = EF.Property<ImportBatchId>(i, "BatchId"),
                i.TrackId,
                i.StatusChangedAt,
            })
            .ToListAsync(cancellationToken);

        return [.. found
            .OrderByDescending(i => i.StatusChangedAt)
            .Select(i => new PreviousImport(i.ExternalId, i.BatchId.Value, i.TrackId, i.StatusChangedAt))];
    }

    private IQueryable<ImportBatch> WithChildren()
        => _context.ImportBatches
            .AsNoTracking()
            .Include(b => b.Items)
            .Include(b => b.Albums)
            .AsSplitQuery();

    private static ImportBatchDetails ToDetails(ImportBatch batch)
        => new(
            batch.Id.Value,
            batch.RequestedBy.Value,
            batch.Status.Value,
            batch.PublishAnywayRequested,
            batch.CreatedAtUtc,
            batch.CompletedAtUtc,
            [.. batch.Albums.Select(a => new ImportBatchAlbumSummary(
                a.Id.Value,
                a.DisplayName,
                a.AlbumId,
                a.ExistingAlbumId is null,
                a.Status.Value,
                [.. a.PublishErrors.Select(e => new ImportFailureErrorSummary(e.Code, e.Message))]))],
            [.. batch.Items.OrderBy(i => i.Position).Select(i => new ImportBatchItemSummary(
                i.Id.Value,
                i.Position,
                i.Title,
                i.AlbumKey,
                i.Source.Provider,
                i.Source.ExternalId,
                i.Status.Value,
                i.FailureReason,
                i.FailureStage?.Value,
                [.. i.FailureErrors.Select(e => new ImportFailureErrorSummary(e.Code, e.Message))],
                i.Attempts,
                i.TrackId))]);

    private static ImportBatchSummary ToSummary(ImportBatch batch)
        => new(
            batch.Id.Value,
            batch.Status.Value,
            batch.CreatedAtUtc,
            batch.CompletedAtUtc,
            batch.Items.Count,
            batch.Items.Count(i => i.Status.IsReady),
            batch.Items.Count(i => i.Status.IsFailed),
            [.. batch.Albums.Select(a => a.DisplayName)]);
}
