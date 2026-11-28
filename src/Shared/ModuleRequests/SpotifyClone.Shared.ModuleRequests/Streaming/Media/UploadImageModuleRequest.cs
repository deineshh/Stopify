using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Commands;

namespace SpotifyClone.Shared.ModuleRequests.Streaming.Media;

/// <summary>Uploads a local image file; conversion to WebP runs in the background. Returns the image ID.</summary>
public sealed record UploadImageModuleRequest(
    string FilePath)
    : ICommand<Guid>;
