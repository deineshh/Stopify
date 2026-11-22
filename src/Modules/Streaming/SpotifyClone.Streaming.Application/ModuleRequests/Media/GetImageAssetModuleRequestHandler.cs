using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Queries;
using SpotifyClone.Shared.BuildingBlocks.Application.Results;
using SpotifyClone.Shared.Kernel.IDs;
using SpotifyClone.Shared.ModuleRequests.Streaming.Media;
using SpotifyClone.Streaming.Application.Abstractions;
using SpotifyClone.Streaming.Application.Errors;
using SpotifyClone.Streaming.Domain.Aggregates.ImageAssets;

namespace SpotifyClone.Streaming.Application.ModuleRequests.Media;

/// <summary>Tells other modules whether an image is converted yet, with the metadata Catalog's link commands need.</summary>
internal sealed class GetImageAssetModuleRequestHandler(
    IStreamingUnitOfWork unit)
    : IQueryHandler<GetImageAssetModuleRequest, ImageAssetModuleDto>
{
    private readonly IStreamingUnitOfWork _unit = unit;

    public async Task<Result<ImageAssetModuleDto>> Handle(
        GetImageAssetModuleRequest request,
        CancellationToken cancellationToken)
    {
        ImageAsset? imageAsset = await _unit.ImageAssets.GetByIdAsync(
            ImageId.From(request.ImageId),
            cancellationToken);
        if (imageAsset is null)
        {
            return Result.Failure<ImageAssetModuleDto>(MediaErrors.MediaAssetNotFound);
        }

        return imageAsset.Metadata is null || !imageAsset.IsReady
            ? new ImageAssetModuleDto(request.ImageId, false, 0, 0, string.Empty, 0)
            : new ImageAssetModuleDto(
                request.ImageId,
                true,
                imageAsset.Metadata.Width,
                imageAsset.Metadata.Height,
                imageAsset.Metadata.FileType.Value,
                imageAsset.Metadata.SizeInBytes);
    }
}
