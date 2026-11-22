using MediatR;
using Microsoft.Extensions.Logging;
using SpotifyClone.Shared.BuildingBlocks.Application.Results;
using SpotifyClone.Shared.IntegrationEvents.Streaming.AudioAssets;
using SpotifyClone.Streaming.Application.Abstractions;
using SpotifyClone.Streaming.Application.Abstractions.Services;
using SpotifyClone.Streaming.Application.Abstractions.Services.Models;
using SpotifyClone.Streaming.Domain.Aggregates.AudioAssets;
using SpotifyClone.Streaming.Domain.Aggregates.AudioAssets.Enums;
using SpotifyClone.Streaming.Domain.Aggregates.AudioAssets.ValueObjects;

namespace SpotifyClone.Streaming.Application.Jobs;

public sealed class AudioConversionJob(
    IStreamingUnitOfWork unit,
    IMediaService mediaService,
    IFileStorage storage,
    IPublisher publisher,
    ILogger<AudioConversionJob> logger)
{
    private readonly IStreamingUnitOfWork _unit = unit;
    private readonly IMediaService _mediaService = mediaService;
    private readonly IFileStorage _storage = storage;
    private readonly IPublisher _publisher = publisher;
    private readonly ILogger<AudioConversionJob> _logger = logger;

    public async Task ProcessAsync(
        Guid audioId,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Starting background conversion for {AudioId}", audioId);

        // Enqueued after the upload transaction commits, so the asset exists unless it was deleted since.
        AudioAsset? audioAsset = await _unit.AudioAssets.GetByIdAsync(
            AudioAssetId.From(audioId),
            cancellationToken);
        if (audioAsset is null)
        {
            _logger.LogWarning("Audio asset {AudioId} no longer exists, nothing to convert.", audioId);
            return;
        }

        if (audioAsset.Status.IsUploaded)
        {
            _logger.LogInformation("Audio asset {AudioId} is already converted.", audioId);
            return;
        }

        string workDir = audioId.ToString();
        string localTempDir = Path.Combine(_storage.GetLocalConversionRootPath(), workDir);
        string? srcPath = Directory.Exists(localTempDir)
            ? Directory.GetFiles(localTempDir, "source.*").FirstOrDefault()
            : null;

        if (srcPath is null)
        {
            await PublishFailureAsync(audioAsset, "The uploaded source file was not found.", cancellationToken);
            return;
        }

        long totalSizeInBytes = 0;
        AudioMetadata metadata;

        try
        {
            Result result = await _mediaService.ConvertToHlsDashAsync(srcPath, audioId);
            if (result.IsFailure)
            {
                _logger.LogError("Conversion failed: {Error}", result.Errors[0].Description);
                await PublishFailureAsync(audioAsset, result.Errors[0].Description, cancellationToken);
                return;
            }

            string[] files = Directory.GetFiles(localTempDir, "*", SearchOption.AllDirectories);
            foreach (string fullPath in files)
            {
                if (string.Equals(fullPath, srcPath, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                var fileInfo = new FileInfo(fullPath);
                totalSizeInBytes += fileInfo.Length;

                string relative = Path.GetRelativePath(localTempDir, fullPath);
                string relativePath = $"{audioId}/{relative.Replace(Path.DirectorySeparatorChar, '/')}";
                await using FileStream fs = File.OpenRead(fullPath);
                await _storage.SaveAudioFileAsync(fs, relativePath);
            }

            metadata = await _mediaService.GetAudioMetadataAsync(srcPath);
        }
        catch (Exception ex)
        {
            await _storage.DeleteAudioFileAsync(workDir);
            _logger.LogError(ex, "Critical error in background job while converting");
            throw;
        }
        finally
        {
            await _storage.DeleteTempDirectoryFromLocal(workDir);
        }

        audioAsset.MarkAsUploaded(
            metadata.Duration,
            AudioFormat.From(metadata.Format),
            totalSizeInBytes);

        await _unit.CommitAsync(cancellationToken);

        _logger.LogInformation("Job finished successfully for {AudioId}", audioId);
    }

    private async Task PublishFailureAsync(
        AudioAsset audioAsset,
        string reason,
        CancellationToken cancellationToken)
    {
        _logger.LogError(
            "Audio asset {AudioId} could not be converted: {Reason}",
            audioAsset.Id.Value,
            reason);

        if (audioAsset.TrackId is null)
        {
            return;
        }

        await _publisher.Publish(
            new AudioUploadFailedIntegrationEvent(
                audioAsset.Id.Value,
                audioAsset.TrackId.Value,
                reason),
            cancellationToken);
    }
}
