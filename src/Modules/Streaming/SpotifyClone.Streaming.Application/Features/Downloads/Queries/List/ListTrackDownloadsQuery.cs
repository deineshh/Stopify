using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Queries;

namespace SpotifyClone.Streaming.Application.Features.Downloads.Queries.List;

/// <summary>What the current User needs to download these Tracks to a device. Only for Premium.</summary>
public sealed record ListTrackDownloadsQuery(
    IReadOnlyList<Guid> TrackIds,
    DownloadQuality Quality)
    : IQuery<TrackDownloadList>;
