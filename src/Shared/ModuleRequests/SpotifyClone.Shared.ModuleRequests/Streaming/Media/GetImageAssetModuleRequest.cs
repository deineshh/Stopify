using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Queries;

namespace SpotifyClone.Shared.ModuleRequests.Streaming.Media;

public sealed record GetImageAssetModuleRequest(
    Guid ImageId)
    : IQuery<ImageAssetModuleDto>;
