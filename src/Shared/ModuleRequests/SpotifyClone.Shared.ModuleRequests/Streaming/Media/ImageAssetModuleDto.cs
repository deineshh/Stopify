namespace SpotifyClone.Shared.ModuleRequests.Streaming.Media;

public sealed record ImageAssetModuleDto(
    Guid ImageId,
    bool IsReady,
    int Width,
    int Height,
    string FileType,
    long SizeInBytes);
