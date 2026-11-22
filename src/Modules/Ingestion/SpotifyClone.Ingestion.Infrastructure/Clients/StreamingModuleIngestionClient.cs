using MediatR;
using SpotifyClone.Ingestion.Application.Abstractions.Clients;
using SpotifyClone.Shared.BuildingBlocks.Application.Results;
using SpotifyClone.Shared.ModuleRequests.Streaming.Media;

namespace SpotifyClone.Ingestion.Infrastructure.Clients;

internal sealed class StreamingModuleIngestionClient(
    ISender sender)
    : IStreamingModuleIngestionClient
{
    private readonly ISender _sender = sender;

    public Task<Result<Guid>> UploadAudioAsync(
        Guid trackId,
        string filePath,
        CancellationToken cancellationToken = default)
        => _sender.Send(new UploadAudioModuleRequest(trackId, filePath), cancellationToken);

    public Task<Result<Guid>> UploadImageAsync(
        string filePath,
        CancellationToken cancellationToken = default)
        => _sender.Send(new UploadImageModuleRequest(filePath), cancellationToken);

    public Task<Result<ImageAssetModuleDto>> GetImageAsync(
        Guid imageId,
        CancellationToken cancellationToken = default)
        => _sender.Send(new GetImageAssetModuleRequest(imageId), cancellationToken);
}
