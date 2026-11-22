using Microsoft.Extensions.Logging;
using SpotifyClone.Ingestion.Application.Abstractions;
using SpotifyClone.Ingestion.Application.Abstractions.Services;
using SpotifyClone.Ingestion.Application.Jobs.Steps;
using SpotifyClone.Ingestion.Domain.Aggregates.ImportBatches;
using SpotifyClone.Ingestion.Domain.Aggregates.ImportBatches.ValueObjects;
using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Primitives;
using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Services;

namespace SpotifyClone.Ingestion.Application.Jobs;

/// <summary>
/// Moves an import forward as far as it can: download, create artists and albums, create tracks in order,
/// hand audio to Streaming, publish finished albums. It runs after Save, after every song that becomes
/// ready or fails, and after a retry; each run skips what earlier runs already did.
/// </summary>
public sealed class ImportBatchJob(
    IIngestionUnitOfWork unit,
    ImportDownloadStep downloadStep,
    ImportCatalogStep catalogStep,
    IImportBatchLock batchLock,
    IBackgroundJobService jobService,
    ICurrentUser currentUser,
    ILogger<ImportBatchJob> logger)
{
    private static readonly TimeSpan _busyRetryDelay = TimeSpan.FromSeconds(5);
    private static readonly TimeSpan _coverRetryDelay = TimeSpan.FromSeconds(10);

    private readonly IIngestionUnitOfWork _unit = unit;
    private readonly ImportDownloadStep _downloadStep = downloadStep;
    private readonly ImportCatalogStep _catalogStep = catalogStep;
    private readonly IImportBatchLock _batchLock = batchLock;
    private readonly IBackgroundJobService _jobService = jobService;
    private readonly ICurrentUser _currentUser = currentUser;
    private readonly ILogger<ImportBatchJob> _logger = logger;

    public async Task RunAsync(
        Guid batchId,
        CancellationToken cancellationToken = default)
    {
        using IDisposable? batchHandle = _batchLock.TryAcquire(batchId);
        if (batchHandle is null)
        {
            // Another run is working on this batch; this one checks again shortly.
            RunLater(batchId, _busyRetryDelay);
            return;
        }

        ImportBatch? batch = await _unit.ImportBatches.GetByIdAsync(ImportBatchId.From(batchId), cancellationToken);
        if (batch is null || batch.IsFinished)
        {
            return;
        }

        _logger.LogInformation("Import {BatchId} is running.", batchId);

        // Catalog's ownership rules apply to the user who started the import.
        _currentUser.SetUser(batch.RequestedBy.Value, batch.RequestedByRole, false);

        batch.Start();
        await _unit.CommitAsync(cancellationToken);

        await _downloadStep.RunAsync(batch, cancellationToken);
        await _catalogStep.CreateArtistsAsync(batch, cancellationToken);

        if (!await _catalogStep.PrepareAlbumsAsync(batch, cancellationToken))
        {
            // A cover is still converting to WebP; Catalog needs its size before it can link it.
            RunLater(batchId, _coverRetryDelay);
            return;
        }

        await _catalogStep.CreateTracksAsync(batch, cancellationToken);
        await _catalogStep.UploadAudioAsync(batch, cancellationToken);
        await _catalogStep.PublishFinishedAlbumsAsync(batch, cancellationToken);

        batch.RefreshStatus();
        await _unit.CommitAsync(cancellationToken);

        if (batch.IsFinished)
        {
            _downloadStep.DeleteDownloads(batch);
            _logger.LogInformation("Import {BatchId} finished as {Status}.", batchId, batch.Status.Value);
        }
    }

    private void RunLater(Guid batchId, TimeSpan delay)
        => _jobService.Schedule<ImportBatchJob>(
            BackgroundJobQueues.Ingestion,
            job => job.RunAsync(batchId, CancellationToken.None),
            delay);
}
