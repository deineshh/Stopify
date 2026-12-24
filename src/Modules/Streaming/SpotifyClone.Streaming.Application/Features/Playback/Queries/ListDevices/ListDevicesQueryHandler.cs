using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Primitives;
using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Queries;
using SpotifyClone.Shared.BuildingBlocks.Application.Results;
using SpotifyClone.Shared.Kernel.IDs;
using SpotifyClone.Streaming.Application.Abstractions.Data;
using SpotifyClone.Streaming.Application.Abstractions.Services;
using SpotifyClone.Streaming.Application.Errors;

namespace SpotifyClone.Streaming.Application.Features.Playback.Queries.ListDevices;

internal sealed class ListDevicesQueryHandler(
    IConnectedDeviceRegistry connectedDevices,
    IPlaybackSessionReadService playbackSessionReadService,
    ICurrentUser currentUser)
    : IQueryHandler<ListDevicesQuery, DeviceList>
{
    private readonly IConnectedDeviceRegistry _connectedDevices = connectedDevices;
    private readonly IPlaybackSessionReadService _playbackSessionReadService = playbackSessionReadService;
    private readonly ICurrentUser _currentUser = currentUser;

    public async Task<Result<DeviceList>> Handle(
        ListDevicesQuery request,
        CancellationToken cancellationToken)
    {
        if (!_currentUser.IsAuthenticated)
        {
            return Result.Failure<DeviceList>(PlaybackErrors.NotLoggedIn);
        }

        var userId = UserId.From(_currentUser.Id);
        PlaybackSessionDetails? session = await _playbackSessionReadService.GetDetails(userId, cancellationToken);

        return new DeviceList([.. _connectedDevices
            .GetAllByUserId(userId)
            .Select(d => new DeviceSummary(d.Id, d.Name, d.Type, IsActive: d.Id == session?.DeviceId, d.Volume))]);
    }
}
