using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Commands;

namespace SpotifyClone.Shared.ModuleRequests.Catalog.Albums;

/// <summary>Creates a draft album and returns its ID.</summary>
public sealed record CreateAlbumModuleRequest(
    string Title,
    IReadOnlyList<Guid> MainArtistIds)
    : ICommand<Guid>;
