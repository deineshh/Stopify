using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Commands;
using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Primitives;
using SpotifyClone.Shared.BuildingBlocks.Application.Results;
using SpotifyClone.Shared.Kernel.IDs;
using SpotifyClone.Streaming.Application.Abstractions;
using SpotifyClone.Streaming.Application.Abstractions.Services;
using SpotifyClone.Streaming.Application.Errors;
using SpotifyClone.Streaming.Domain.Aggregates.PlaybackSessions;
using SpotifyClone.Streaming.Domain.ValueObjects;

namespace SpotifyClone.Streaming.Application.Features.Playback.Commands.Pause;

internal sealed class PausePlaybackCommandHandler(
    IStreamingUnitOfWork unit,
    ICurrentUser currentUser,
    IStreamingNotificationClient notificationClient)
    : ICommandHandler<PausePlaybackCommand, PausePlaybackCommandResult>
{
    private readonly IStreamingUnitOfWork _unit = unit;
    private readonly ICurrentUser _currentUser = currentUser;
    private readonly IStreamingNotificationClient _notificationClient = notificationClient;

    public async Task<Result<PausePlaybackCommandResult>> Handle(
        PausePlaybackCommand request,
        CancellationToken cancellationToken)
    {
        if (!_currentUser.IsAuthenticated)
        {
            return Result.Failure<PausePlaybackCommandResult>(PlaybackErrors.NotLoggedIn);
        }

        PlaybackSession? session = await _unit.PlaybackSessions.GetByUserIdAsync(
            UserId.From(_currentUser.Id), cancellationToken);
        if (session is null)
        {
            return Result.Failure<PausePlaybackCommandResult>(PlaybackErrors.SessionNotFound);
        }

        DeviceId oldDeviceId = session.DeviceId;
        session.Pause(DeviceId.From(request.DeviceId));

        await _unit.PlaybackSessions.SaveAsync(session, cancellationToken);

        // The session moved here from another device: that one must stop playing.
        if (oldDeviceId != session.DeviceId)
        {
            await _notificationClient.SendStopPlaybackSignalAsync(
                session.UserId, oldDeviceId, cancellationToken);
        }

        return new PausePlaybackCommandResult();
    }
}
