using MediatR;
using SpotifyClone.Search.Application.Abstractions.Clients;
using SpotifyClone.Shared.BuildingBlocks.Application.Results;
using SpotifyClone.Shared.Kernel.Contracts.Playlists;
using SpotifyClone.Shared.ModuleRequests.Playlists.Playlists;

namespace SpotifyClone.Search.Infrastructure.Clients;

/// <summary>Sends module requests to Playlists in process.</summary>
internal sealed class PlaylistsModuleSearchClient(
    ISender sender)
    : IPlaylistsModuleSearchClient
{
    private readonly ISender _sender = sender;

    public Task<Result<IReadOnlyList<PlaylistSharedDto>>> GetAllPlaylistsAsync(
        CancellationToken cancellationToken = default)
        => _sender.Send(new ListAllPlaylistsModuleRequest(), cancellationToken);
}
