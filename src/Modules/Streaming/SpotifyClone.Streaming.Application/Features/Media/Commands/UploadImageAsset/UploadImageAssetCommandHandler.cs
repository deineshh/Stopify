using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Commands;
using SpotifyClone.Shared.BuildingBlocks.Application.Results;
using SpotifyClone.Shared.BuildingBlocks.Domain.Primitives;
using SpotifyClone.Shared.Kernel.IDs;
using SpotifyClone.Streaming.Application.Abstractions;
using SpotifyClone.Streaming.Application.Abstractions.Services;
using SpotifyClone.Streaming.Application.Errors;
using SpotifyClone.Streaming.Domain.Aggregates.ImageAssets;

namespace SpotifyClone.Streaming.Application.Features.Media.Commands.UploadImageAsset;

internal sealed class UploadImageAssetCommandHandler(
    IStreamingUnitOfWork unit,
    IFileStorage storage)
    : ICommandHandler<UploadImageAssetCommand, UploadImageAssetCommandResult>
{
    private readonly IStreamingUnitOfWork _unit = unit;
    private readonly IFileStorage _storage = storage;

    public async Task<Result<UploadImageAssetCommandResult>> Handle(
        UploadImageAssetCommand request,
        CancellationToken cancellationToken)
    {
        var imageId = Guid.NewGuid();
        string extension = Path.GetExtension(request.FileName);
        string relativeSrcPath = $"{imageId}/source{extension}";

        try
        {
            await _storage.SaveTempFileToLocal(request.FileStream, relativeSrcPath);
        }
        catch (DomainExceptionBase)
        {
            throw;
        }
        catch
        {
            return Result.Failure<UploadImageAssetCommandResult>(MediaErrors.ImageUploadFailed);
        }

        // The conversion job is enqueued by ImageAssetCreatedDomainEventHandler,
        // after this transaction commits, so the job always finds the asset.
        var imageAsset = ImageAsset.Create(ImageId.From(imageId), false, null);
        await _unit.ImageAssets.AddAsync(imageAsset, cancellationToken);

        return new UploadImageAssetCommandResult(imageId);
    }
}
