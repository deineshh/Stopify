using SpotifyClone.Ingestion.Domain.Aggregates.ImportBatches.ValueObjects;

namespace SpotifyClone.Ingestion.Domain.Aggregates.ImportBatches;

public interface IImportBatchRepository
{
    Task<ImportBatch?> GetByIdAsync(
        ImportBatchId id,
        CancellationToken cancellationToken = default);

    Task<ImportBatch?> GetByTrackIdAsync(
        Guid trackId,
        CancellationToken cancellationToken = default);

    Task<ImportBatch?> GetByAudioAssetIdAsync(
        Guid audioAssetId,
        CancellationToken cancellationToken = default);

    Task<IEnumerable<ImportBatch>> GetWithItemsConvertingSinceAsync(
        DateTimeOffset changedBefore,
        CancellationToken cancellationToken = default);

    Task AddAsync(
        ImportBatch importBatch,
        CancellationToken cancellationToken = default);
}
