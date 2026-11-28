using SpotifyClone.Shared.BuildingBlocks.Application.Results;
using SpotifyClone.Shared.ModuleRequests.Streaming.Media;

namespace SpotifyClone.Ingestion.Application.Abstractions.Clients;

public interface IStreamingModuleIngestionClient
{
    Task<Result<Guid>> UploadAudioAsync(
        Guid trackId,
        string filePath,
        CancellationToken cancellationToken = default);

    Task<Result<Guid>> UploadImageAsync(
        string filePath,
        CancellationToken cancellationToken = default);

    Task<Result<ImageAssetModuleDto>> GetImageAsync(
        Guid imageId,
        CancellationToken cancellationToken = default);
}
