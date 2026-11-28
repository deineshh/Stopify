using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Commands;

namespace SpotifyClone.Shared.ModuleRequests.Catalog.Tracks;

public sealed record DeleteTrackModuleRequest(
    Guid TrackId)
    : ICommand;
