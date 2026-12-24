using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Commands;
using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Primitives;
using SpotifyClone.Shared.BuildingBlocks.Application.Results;
using SpotifyClone.Shared.Kernel.IDs;
using SpotifyClone.Streaming.Application.Abstractions;
using SpotifyClone.Streaming.Application.Abstractions.Services;
using SpotifyClone.Streaming.Application.Errors;
using SpotifyClone.Streaming.Domain.Aggregates.PlaybackSessions;

namespace SpotifyClone.Streaming.Application.Features.Playback.Commands.LogOutDevices;

internal sealed class LogOutDevicesCommandHandler(
    IStreamingUnitOfWork unit,
    IStreamingNotificationClient notificationClient,
    ICurrentUser currentUser)
    : ICommandHandler<LogOutDevicesCommand, LogOutDevicesCommandResult>
{
    private readonly IStreamingUnitOfWork _unit = unit;
    private readonly IStreamingNotificationClient _notificationClient = notificationClient;
    private readonly ICurrentUser _currentUser = currentUser;

    public async Task<Result<LogOutDevicesCommandResult>> Handle(
        LogOutDevicesCommand request,
        CancellationToken cancellationToken)
    {
        if (!_currentUser.IsAuthenticated)
        {
            return Result.Failure<LogOutDevicesCommandResult>(PlaybackErrors.NotLoggedIn);
        }

        var userId = UserId.From(_currentUser.Id);

        // The music stops with them.
        PlaybackSession? session = await _unit.PlaybackSessions.GetByUserIdAsync(userId, cancellationToken);
        if (session is not null)
        {
            session.Pause(session.DeviceId);
            await _unit.PlaybackSessions.SaveAsync(session, cancellationToken);
        }

        await _notificationClient.SendLogoutSignalAsync(userId, cancellationToken);

        return new LogOutDevicesCommandResult();
    }
}
