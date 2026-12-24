using SpotifyClone.Shared.BuildingBlocks.Application.Results;
using SpotifyClone.Shared.Kernel.Contracts.Playlists;

namespace SpotifyClone.Search.Application.Abstractions.Clients;

public interface IPlaylistsModuleSearchClient
{
    Task<Result<IReadOnlyList<PlaylistSharedDto>>> GetAllPlaylistsAsync(
        CancellationToken cancellationToken = default);
}
