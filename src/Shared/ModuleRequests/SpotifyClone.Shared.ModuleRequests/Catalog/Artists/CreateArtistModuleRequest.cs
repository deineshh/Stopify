using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Commands;

namespace SpotifyClone.Shared.ModuleRequests.Catalog.Artists;

/// <summary>Creates an artist owned by the current user and returns its ID.</summary>
public sealed record CreateArtistModuleRequest(
    string Name)
    : ICommand<Guid>;
