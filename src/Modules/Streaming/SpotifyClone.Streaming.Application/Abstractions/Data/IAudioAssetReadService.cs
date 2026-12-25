using SpotifyClone.Shared.Kernel.IDs;
using SpotifyClone.Streaming.Domain.Aggregates.AudioAssets.ValueObjects;

namespace SpotifyClone.Streaming.Application.Abstractions.Data;

public interface IAudioAssetReadService
{
    Task<AudioAssetId?> GetByTrackId(
        TrackId trackId,
        CancellationToken cancellationToken = default);

    /// <summary>The audio of these Tracks. Ones that have none, or that's still being converted, are left out.</summary>
    Task<IReadOnlyDictionary<TrackId, AudioAssetId>> ListUploadedByTrackIdsAsync(
        IReadOnlyCollection<TrackId> trackIds,
        CancellationToken cancellationToken = default);
}
