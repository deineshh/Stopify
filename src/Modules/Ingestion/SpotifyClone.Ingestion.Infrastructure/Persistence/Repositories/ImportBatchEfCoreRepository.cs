using Microsoft.EntityFrameworkCore;
using SpotifyClone.Ingestion.Domain.Aggregates.ImportBatches;
using SpotifyClone.Ingestion.Domain.Aggregates.ImportBatches.Enums;
using SpotifyClone.Ingestion.Domain.Aggregates.ImportBatches.ValueObjects;
using SpotifyClone.Ingestion.Infrastructure.Persistence.Database;

namespace SpotifyClone.Ingestion.Infrastructure.Persistence.Repositories;

internal sealed class ImportBatchEfCoreRepository(IngestionAppDbContext context)
    : IImportBatchRepository
{
    private readonly DbSet<ImportBatch> _batches = context.ImportBatches;

    public async Task<ImportBatch?> GetByIdAsync(
        ImportBatchId id,
        CancellationToken cancellationToken = default)
        => await WithChildren()
            .SingleOrDefaultAsync(b => b.Id == id, cancellationToken);

    public async Task<ImportBatch?> GetByTrackIdAsync(
        Guid trackId,
        CancellationToken cancellationToken = default)
        => await WithChildren()
            .Where(b => b.Items.Any(i => i.TrackId == trackId))
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<ImportBatch?> GetByAudioAssetIdAsync(
        Guid audioAssetId,
        CancellationToken cancellationToken = default)
        => await WithChildren()
            .Where(b => b.Items.Any(i => i.AudioAssetId == audioAssetId))
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<IEnumerable<ImportBatch>> GetWithItemsConvertingSinceAsync(
        DateTimeOffset changedBefore,
        CancellationToken cancellationToken = default)
        => await WithChildren()
            .Where(b => b.Items.Any(i => i.Status == ImportItemStatus.Converting && i.StatusChangedAt < changedBefore))
            .ToListAsync(cancellationToken);

    public async Task AddAsync(
        ImportBatch importBatch,
        CancellationToken cancellationToken = default)
        => await _batches.AddAsync(importBatch, cancellationToken);

    private IQueryable<ImportBatch> WithChildren()
        => _batches
            .Include(b => b.Items)
            .Include(b => b.Artists)
            .Include(b => b.Albums)
            .AsSplitQuery();
}
