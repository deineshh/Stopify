using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Primitives;
using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Queries;
using SpotifyClone.Shared.BuildingBlocks.Application.Results;
using SpotifyClone.Shared.Kernel.IDs;
using SpotifyClone.Streaming.Application.Abstractions.Data;
using SpotifyClone.Streaming.Application.Abstractions.Services;
using SpotifyClone.Streaming.Application.Errors;
using SpotifyClone.Streaming.Domain.Aggregates.AudioAssets.ValueObjects;

namespace SpotifyClone.Streaming.Application.Features.Downloads.Queries.List;

internal sealed class ListTrackDownloadsQueryHandler(
    IAudioAssetReadService audioAssetReadService,
    IFileStorage storage,
    ICurrentUser currentUser)
    : IQueryHandler<ListTrackDownloadsQuery, TrackDownloadList>
{
    private static readonly TimeSpan _offlinePeriod = TimeSpan.FromDays(30);

    private readonly IAudioAssetReadService _audioAssetReadService = audioAssetReadService;
    private readonly IFileStorage _storage = storage;
    private readonly ICurrentUser _currentUser = currentUser;

    public async Task<Result<TrackDownloadList>> Handle(
        ListTrackDownloadsQuery request,
        CancellationToken cancellationToken)
    {
        if (!_currentUser.IsAuthenticated)
        {
            return Result.Failure<TrackDownloadList>(DownloadErrors.NotLoggedIn);
        }

        if (!_currentUser.IsPremium)
        {
            return Result.Failure<TrackDownloadList>(DownloadErrors.PremiumRequired);
        }

        IReadOnlyDictionary<TrackId, AudioAssetId> audioAssets
            = await _audioAssetReadService.ListUploadedByTrackIdsAsync(
                [.. request.TrackIds.Distinct().Select(TrackId.From)],
                cancellationToken);

        string baseUrl = _storage.GetAudioRootPath();
        // The order of the qualities in the conversion (see FfmpegMediaService).
        string playlist = request.Quality == DownloadQuality.High ? "media_1.m3u8" : "media_0.m3u8";

        return new TrackDownloadList(
            [.. audioAssets.Select(a => new TrackDownload(a.Key.Value, $"{baseUrl}/{a.Value.Value}/{playlist}"))],
            DateTimeOffset.UtcNow + _offlinePeriod);
    }
}
