using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Commands;

namespace SpotifyClone.Shared.ModuleRequests.Streaming.Media;

/// <summary>Uploads a local audio file for a track; conversion runs in the background. Returns the audio asset ID.</summary>
public sealed record UploadAudioModuleRequest(
    Guid TrackId,
    string FilePath)
    : ICommand<Guid>;
