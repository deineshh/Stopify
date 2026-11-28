using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Commands;

namespace SpotifyClone.Shared.ModuleRequests.Catalog.Albums;

public sealed record UnpublishAlbumModuleRequest(
    Guid AlbumId)
    : ICommand;
