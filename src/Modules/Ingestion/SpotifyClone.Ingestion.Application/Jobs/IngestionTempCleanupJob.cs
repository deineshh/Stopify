using Microsoft.Extensions.Logging;
using SpotifyClone.Ingestion.Application.Abstractions;
using SpotifyClone.Ingestion.Application.Abstractions.Services;
using SpotifyClone.Ingestion.Domain.Aggregates.ImportBatches;
using SpotifyClone.Ingestion.Domain.Aggregates.ImportBatches.ValueObjects;

namespace SpotifyClone.Ingestion.Application.Jobs;

/// <summary>Deletes downloads of finished imports, and anything older than a day (a retry downloads again).</summary>
public sealed class IngestionTempCleanupJob(
    IIngestionUnitOfWork unit,
    IIngestionFileStorage files,
    ILogger<IngestionTempCleanupJob> logger)
{
    private static readonly TimeSpan _maxAge = TimeSpan.FromHours(24);

    private readonly IIngestionUnitOfWork _unit = unit;
    private readonly IIngestionFileStorage _files = files;
    private readonly ILogger<IngestionTempCleanupJob> _logger = logger;

    public async Task ProcessAsync(
        CancellationToken cancellationToken = default)
    {
        DateTimeOffset cutoff = DateTimeOffset.UtcNow - _maxAge;
        int deleted = 0;

        foreach (StoredBatchDirectory directory in _files.ListBatchDirectories())
        {
            ImportBatch? batch = await _unit.ImportBatches.GetByIdAsync(
                ImportBatchId.From(directory.BatchId),
                cancellationToken);

            if (batch is null || batch.IsFinished || directory.LastWriteTimeUtc < cutoff)
            {
                _files.DeleteBatchDirectory(directory.BatchId);
                deleted++;
            }
        }

        _logger.LogInformation("Deleted the downloads of {Count} imports.", deleted);
    }
}
