using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Commands;
using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Primitives;
using SpotifyClone.Shared.BuildingBlocks.Application.Results;
using SpotifyClone.Shared.Kernel.IDs;
using SpotifyClone.Streaming.Application.Abstractions.Data;
using SpotifyClone.Streaming.Application.Abstractions.Services;
using SpotifyClone.Streaming.Application.Errors;
using SpotifyClone.Streaming.Application.Features.Playback.Queries;
using SpotifyClone.Streaming.Domain.ValueObjects;

namespace SpotifyClone.Streaming.Application.Features.Playback.Commands.Control;

internal sealed class ControlPlaybackCommandHandler(
    IPlaybackSessionReadService playbackSessionReadService,
    IConnectedDeviceRegistry connectedDevices,
    IStreamingNotificationClient notificationClient,
    ICurrentUser currentUser)
    : ICommandHandler<ControlPlaybackCommand, ControlPlaybackCommandResult>
{
    private readonly IPlaybackSessionReadService _playbackSessionReadService = playbackSessionReadService;
    private readonly IConnectedDeviceRegistry _connectedDevices = connectedDevices;
    private readonly IStreamingNotificationClient _notificationClient = notificationClient;
    private readonly ICurrentUser _currentUser = currentUser;

    public async Task<Result<ControlPlaybackCommandResult>> Handle(
        ControlPlaybackCommand request,
        CancellationToken cancellationToken)
    {
        if (!_currentUser.IsAuthenticated)
        {
            return Result.Failure<ControlPlaybackCommandResult>(PlaybackErrors.NotLoggedIn);
        }

        var userId = UserId.From(_currentUser.Id);
        PlaybackSessionDetails? session = await _playbackSessionReadService.GetDetails(userId, cancellationToken);
        if (session is null)
        {
            return Result.Failure<ControlPlaybackCommandResult>(PlaybackErrors.SessionNotFound);
        }

        // It plays there already, so it has nothing to pass on.
        if (session.DeviceId == request.DeviceId)
        {
            return Result.Failure<ControlPlaybackCommandResult>(PlaybackErrors.InvalidDevice);
        }

        if (_connectedDevices.GetAllByUserId(userId).All(d => d.Id != session.DeviceId))
        {
            return Result.Failure<ControlPlaybackCommandResult>(PlaybackErrors.DeviceNotConnected);
        }

        await _notificationClient.SendPlaybackControlAsync(
            userId, DeviceId.From(session.DeviceId), request.Control, cancellationToken);

        return new ControlPlaybackCommandResult();
    }
}
