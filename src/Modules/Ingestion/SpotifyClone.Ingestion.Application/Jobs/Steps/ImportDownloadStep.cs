using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;
using SpotifyClone.Ingestion.Application.Abstractions;
using SpotifyClone.Ingestion.Application.Abstractions.Clients;
using SpotifyClone.Ingestion.Application.Abstractions.Providers;
using SpotifyClone.Ingestion.Application.Abstractions.Services;
using SpotifyClone.Ingestion.Application.Errors;
using SpotifyClone.Ingestion.Application.Services;
using SpotifyClone.Ingestion.Domain.Aggregates.ImportBatches;
using SpotifyClone.Ingestion.Domain.Aggregates.ImportBatches.Entities;
using SpotifyClone.Ingestion.Domain.Aggregates.ImportBatches.Enums;
using SpotifyClone.Ingestion.Domain.Aggregates.ImportBatches.ValueObjects;
using SpotifyClone.Shared.BuildingBlocks.Application.Results;

namespace SpotifyClone.Ingestion.Application.Jobs.Steps;

/// <summary>
/// First step of an import: downloads every song's audio and the covers new albums need,
/// before anything is created in Catalog, so a published album is unavailable for as short a time as possible.
/// </summary>
public sealed class ImportDownloadStep(
    IIngestionUnitOfWork unit,
    IEnumerable<IAudioSourceProvider> audioProviders,
    ICoverImageService coverImages,
    IIngestionFileStorage files,
    IStreamingModuleIngestionClient streaming,
    ILogger<ImportDownloadStep> logger)
{
    private const int MaxParallelDownloads = 2;

    private readonly IIngestionUnitOfWork _unit = unit;
    private readonly IReadOnlyList<IAudioSourceProvider> _audioProviders = [.. audioProviders];
    private readonly ICoverImageService _coverImages = coverImages;
    private readonly IIngestionFileStorage _files = files;
    private readonly IStreamingModuleIngestionClient _streaming = streaming;
    private readonly ILogger<ImportDownloadStep> _logger = logger;

    public async Task RunAsync(
        ImportBatch batch,
        CancellationToken cancellationToken = default)
    {
        string directory = _files.GetBatchDirectory(batch.Id.Value);

        await DownloadAudioAsync(batch, directory, cancellationToken);
        await PrepareCoversAsync(batch, directory, cancellationToken);
    }

    /// <summary>Downloads are only needed until the import finishes.</summary>
    public void DeleteDownloads(ImportBatch batch)
        => _files.DeleteBatchDirectory(batch.Id.Value);

    private async Task DownloadAudioAsync(
        ImportBatch batch,
        string directory,
        CancellationToken cancellationToken)
    {
        List<ImportItem> items = [.. batch.Items.Where(NeedsDownload)];
        if (items.Count == 0)
        {
            return;
        }

        var outcomes = new ConcurrentDictionary<ImportItemId, DownloadOutcome>();
        await Parallel.ForEachAsync(
            items,
            new ParallelOptions { MaxDegreeOfParallelism = MaxParallelDownloads, CancellationToken = cancellationToken },
            async (item, token) => outcomes[item.Id] = await DownloadAsync(item, directory, token));

        foreach (ImportItem item in items)
        {
            DownloadOutcome outcome = outcomes[item.Id];
            if (outcome.FilePath is not null)
            {
                batch.MarkItemDownloaded(item.Id, outcome.FilePath);
            }
            else
            {
                batch.MarkItemFailed(item.Id, outcome.Failure!);
            }
        }

        await _unit.CommitAsync(cancellationToken);
    }

    private async Task<DownloadOutcome> DownloadAsync(
        ImportItem item,
        string directory,
        CancellationToken cancellationToken)
    {
        // A retried song keeps the file it downloaded before.
        if (item.LocalFilePath is not null && File.Exists(item.LocalFilePath))
        {
            return new DownloadOutcome(item.LocalFilePath, null);
        }

        const string Reason = "Couldn't download the song.";

        IAudioSourceProvider? provider = _audioProviders
            .FirstOrDefault(p => p.Provider == item.Source.Provider);
        if (provider is null)
        {
            return new DownloadOutcome(null, ImportFailures.From(ImportFailureStage.Download, Reason, AudioSourceErrors.NoProvider));
        }

        try
        {
            Result<string> path = await provider.DownloadAudioAsync(
                item.Source.ExternalId,
                directory,
                item.Id.Value.ToString(),
                cancellationToken);

            // The first error says why in the uploader's words; the rest are the downloader's own.
            return path.IsSuccess
                ? new DownloadOutcome(path.Value, null)
                : new DownloadOutcome(null, ImportFailures.From(ImportFailureStage.Download, path.Errors[0].Description, path));
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogWarning(ex, "Downloading {ExternalId} failed.", item.Source.ExternalId);

            return new DownloadOutcome(null, ImportFailures.From(ImportFailureStage.Download, Reason, ex));
        }
    }

    private async Task PrepareCoversAsync(
        ImportBatch batch,
        string directory,
        CancellationToken cancellationToken)
    {
        List<AlbumResolution> albums = [.. batch.Albums.Where(a =>
            a.NeedsCover &&
            a.CoverImageId is null &&
            a.CoverSourceUrl is not null &&
            batch.ItemsOf(a).Any(i => i.IsActive))];

        foreach (AlbumResolution album in albums)
        {
            Result<Guid> imageId = await UploadCoverAsync(album.CoverSourceUrl!, directory, cancellationToken);
            if (imageId.IsSuccess)
            {
                batch.SetAlbumCover(album.Id.Value, imageId.Value);
            }
            else
            {
                FailActiveItems(batch, album, ImportFailures.From(
                    ImportFailureStage.Album,
                    $"Couldn't make a cover for \"{album.DisplayName}\" from the video thumbnail.",
                    imageId));
            }

            await _unit.CommitAsync(cancellationToken);
        }
    }

    private async Task<Result<Guid>> UploadCoverAsync(
        string sourceUrl,
        string directory,
        CancellationToken cancellationToken)
    {
        try
        {
            string coverPath = await _coverImages.DownloadSquareCoverAsync(sourceUrl, directory, cancellationToken);

            return await _streaming.UploadImageAsync(coverPath, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Preparing the cover from {SourceUrl} failed.", sourceUrl);

            return Result.Failure<Guid>(ImportBatchErrors.CoverFailed);
        }
    }

    internal static void FailActiveItems(ImportBatch batch, AlbumResolution album, ImportFailure failure)
    {
        foreach (ImportItem item in batch.ItemsOf(album).Where(i => i.IsActive).ToList())
        {
            batch.MarkItemFailed(item.Id, failure);
        }
    }

    private static bool NeedsDownload(ImportItem item)
        => item.Status.IsQueued ||
            item.Status.IsDownloaded && (item.LocalFilePath is null || !File.Exists(item.LocalFilePath));

    private sealed record DownloadOutcome(
        string? FilePath,
        ImportFailure? Failure);
}
