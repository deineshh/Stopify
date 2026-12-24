using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Queries;

namespace SpotifyClone.Streaming.Application.Features.Playback.Queries.ListDevices;

/// <summary>The current user's devices that are online, so playback can move to them.</summary>
public sealed record ListDevicesQuery
    : IQuery<DeviceList>;
