using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Commands;
using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Primitives;
using SpotifyClone.Shared.BuildingBlocks.Application.Results;
using SpotifyClone.Shared.Kernel.IDs;
using SpotifyClone.Streaming.Application.Abstractions;
using SpotifyClone.Streaming.Application.Abstractions.Data;
using SpotifyClone.Streaming.Application.Errors;
using SpotifyClone.Streaming.Domain.Aggregates.AudioAssets.ValueObjects;
using SpotifyClone.Streaming.Domain.Aggregates.PlaybackHistoryEntries;
using SpotifyClone.Streaming.Domain.Aggregates.PlaybackHistoryEntries.ValueObjects;
using SpotifyClone.Streaming.Domain.ValueObjects;

namespace SpotifyClone.Streaming.Application.Features.Playback.Commands.RecordOfflinePlays;

internal sealed class RecordOfflinePlaysCommandHandler(
    IStreamingUnitOfWork unit,
    IPlaybackHistoryEntryReadService historyReadService,
    IAudioAssetReadService audioAssetReadService,
    ICurrentUser currentUser)
    : ICommandHandler<RecordOfflinePlaysCommand, RecordOfflinePlaysCommandResult>
{
    private readonly IStreamingUnitOfWork _unit = unit;
    private readonly IPlaybackHistoryEntryReadService _historyReadService = historyReadService;
    private readonly IAudioAssetReadService _audioAssetReadService = audioAssetReadService;
    private readonly ICurrentUser _currentUser = currentUser;

    public async Task<Result<RecordOfflinePlaysCommandResult>> Handle(
        RecordOfflinePlaysCommand request,
        CancellationToken cancellationToken)
    {
        if (!_currentUser.IsAuthenticated)
        {
            return Result.Failure<RecordOfflinePlaysCommandResult>(PlaybackErrors.NotLoggedIn);
        }

        // A device that didn't get the answer sends the same plays again.
        IReadOnlySet<PlaybackHistoryEntryId> recordedIds = await _historyReadService.ListExistingIdsAsync(
            [.. request.Plays.Select(p => PlaybackHistoryEntryId.From(p.Id))],
            cancellationToken);

        // Tracks that were deleted in the meantime are left out.
        IReadOnlyDictionary<TrackId, AudioAssetId> audioAssets
            = await _audioAssetReadService.ListUploadedByTrackIdsAsync(
                [.. request.Plays.Select(p => p.TrackId).Distinct().Select(TrackId.From)],
                cancellationToken);

        DateTimeOffset now = DateTimeOffset.UtcNow;
        foreach (OfflinePlay play in request.Plays.DistinctBy(p => p.Id))
        {
            var id = PlaybackHistoryEntryId.From(play.Id);
            var trackId = TrackId.From(play.TrackId);
            if (recordedIds.Contains(id) || !audioAssets.ContainsKey(trackId))
            {
                continue;
            }

            await _unit.PlaybackHistoryEntries.AddAsync(
                PlaybackHistoryEntry.Create(
                    id,
                    UserId.From(_currentUser.Id),
                    trackId,
                    PlaybackContext.From(play.ContextType, play.ContextExternalId),
                    // The device's clock may be ahead.
                    play.PlayedAtUtc > now ? now : play.PlayedAtUtc),
                cancellationToken);
        }

        return new RecordOfflinePlaysCommandResult();
    }
}
