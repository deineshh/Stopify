using Microsoft.Extensions.Logging;
using SpotifyClone.Ingestion.Application.Abstractions;
using SpotifyClone.Ingestion.Application.Errors;
using SpotifyClone.Ingestion.Application.Services;
using SpotifyClone.Ingestion.Domain.Aggregates.ImportBatches;
using SpotifyClone.Ingestion.Domain.Aggregates.ImportBatches.Entities;
using SpotifyClone.Ingestion.Domain.Aggregates.ImportBatches.Enums;
using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Services;

namespace SpotifyClone.Ingestion.Application.Jobs;

/// <summary>
/// Safety net for songs whose conversion never reported back (a crashed worker, a lost event):
/// after 30 minutes they fail, so the import can finish or be retried.
/// </summary>
public sealed class ImportWatchdogJob(
    IIngestionUnitOfWork unit,
    IBackgroundJobService jobService,
    ILogger<ImportWatchdogJob> logger)
{
    private static readonly TimeSpan _conversionTimeout = TimeSpan.FromMinutes(30);

    private readonly IIngestionUnitOfWork _unit = unit;
    private readonly IBackgroundJobService _jobService = jobService;
    private readonly ILogger<ImportWatchdogJob> _logger = logger;

    public async Task ProcessAsync(
        CancellationToken cancellationToken = default)
    {
        DateTimeOffset cutoff = DateTimeOffset.UtcNow - _conversionTimeout;

        IEnumerable<ImportBatch> batches = await _unit.ImportBatches.GetWithItemsConvertingSinceAsync(
            cutoff,
            cancellationToken);

        foreach (ImportBatch batch in batches)
        {
            List<ImportItem> stuck = [.. batch.Items.Where(i => i.Status.IsConverting && i.StatusChangedAt < cutoff)];
            foreach (ImportItem item in stuck)
            {
                batch.MarkItemFailed(item.Id, ImportFailures.From(
                    ImportFailureStage.Conversion,
                    "Converting the audio took too long.",
                    ImportBatchErrors.ConversionTimedOut));
            }

            await _unit.CommitAsync(cancellationToken);

            _logger.LogWarning(
                "Import {BatchId}: {Count} songs timed out while converting.",
                batch.Id.Value,
                stuck.Count);

            Guid batchId = batch.Id.Value;
            _jobService.Enqueue<ImportBatchJob>(
                BackgroundJobQueues.Ingestion,
                job => job.RunAsync(batchId, CancellationToken.None));
        }
    }
}
