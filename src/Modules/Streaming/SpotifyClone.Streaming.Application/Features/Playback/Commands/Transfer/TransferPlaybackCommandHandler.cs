using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Commands;
using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Primitives;
using SpotifyClone.Shared.BuildingBlocks.Application.Results;
using SpotifyClone.Shared.Kernel.IDs;
using SpotifyClone.Streaming.Application.Abstractions;
using SpotifyClone.Streaming.Application.Abstractions.Data;
using SpotifyClone.Streaming.Application.Abstractions.Services;
using SpotifyClone.Streaming.Application.Errors;
using SpotifyClone.Streaming.Domain.Aggregates.AudioAssets.ValueObjects;
using SpotifyClone.Streaming.Domain.Aggregates.PlaybackSessions;
using SpotifyClone.Streaming.Domain.ValueObjects;

namespace SpotifyClone.Streaming.Application.Features.Playback.Commands.Transfer;

internal sealed class TransferPlaybackCommandHandler(
    IStreamingUnitOfWork unit,
    IAudioAssetReadService audioAssetReadService,
    IFileStorage storage,
    ICurrentUser currentUser,
    IConnectedDeviceRegistry connectedDevices,
    IStreamingNotificationClient notificationClient)
    : ICommandHandler<TransferPlaybackCommand, TransferPlaybackCommandResult>
{
    private readonly IStreamingUnitOfWork _unit = unit;
    private readonly IAudioAssetReadService _audioAssetReadService = audioAssetReadService;
    private readonly IFileStorage _storage = storage;
    private readonly ICurrentUser _currentUser = currentUser;
    private readonly IConnectedDeviceRegistry _connectedDevices = connectedDevices;
    private readonly IStreamingNotificationClient _notificationClient = notificationClient;

    public async Task<Result<TransferPlaybackCommandResult>> Handle(
        TransferPlaybackCommand request,
        CancellationToken cancellationToken)
    {
        if (!_currentUser.IsAuthenticated)
        {
            return Result.Failure<TransferPlaybackCommandResult>(PlaybackErrors.NotLoggedIn);
        }

        var userId = UserId.From(_currentUser.Id);
        PlaybackSession? session = await _unit.PlaybackSessions.GetByUserIdAsync(userId, cancellationToken);
        if (session?.TrackId is null)
        {
            return Result.Failure<TransferPlaybackCommandResult>(PlaybackErrors.SessionNotFound);
        }

        // The device asking is there anyway, even if its notifications aren't connected.
        bool toAnotherDevice = request.TargetDeviceId != request.DeviceId;
        if (toAnotherDevice &&
            _connectedDevices.GetAllByUserId(userId).All(d => d.Id != request.TargetDeviceId))
        {
            return Result.Failure<TransferPlaybackCommandResult>(PlaybackErrors.DeviceNotConnected);
        }

        AudioAssetId? id = await _audioAssetReadService.GetByTrackId(session.TrackId, cancellationToken);
        if (id is null)
        {
            return Result.Failure<TransferPlaybackCommandResult>(MediaErrors.MediaAssetNotFound);
        }

        string baseUrl = _storage.GetAudioRootPath();
        string hlsUrl;
        string? dashUrl;
        if (_currentUser.IsPremium)
        {
            hlsUrl = $"{baseUrl}/{id.Value}/master.m3u8";
            dashUrl = $"{baseUrl}/{id.Value}/manifest.mpd";
        }
        else
        {
            hlsUrl = $"{baseUrl}/{id.Value}/media_0.m3u8";
            dashUrl = null;
        }

        DeviceId oldDeviceId = session.DeviceId;
        session.TransferTo(DeviceId.From(request.TargetDeviceId), DateTimeOffset.UtcNow);

        await _unit.PlaybackSessions.SaveAsync(session, cancellationToken);

        if (oldDeviceId != session.DeviceId)
        {
            await _notificationClient.SendStopPlaybackSignalAsync(
                session.UserId, oldDeviceId, cancellationToken);
        }

        // It doesn't know yet: it asks for the stream itself (a transfer from and to itself).
        if (toAnotherDevice)
        {
            await _notificationClient.SendStartPlaybackSignalAsync(
                session.UserId, session.DeviceId, cancellationToken);
        }

        return new TransferPlaybackCommandResult(
            hlsUrl, dashUrl,
            session.CurrentPositionMs,
            session.TrackId.Value);
    }
}
