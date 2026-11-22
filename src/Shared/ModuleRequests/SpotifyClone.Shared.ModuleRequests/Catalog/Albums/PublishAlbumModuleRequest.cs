using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Commands;

namespace SpotifyClone.Shared.ModuleRequests.Catalog.Albums;

public sealed record PublishAlbumModuleRequest(
    Guid AlbumId,
    DateTimeOffset ReleaseDate)
    : ICommand;
