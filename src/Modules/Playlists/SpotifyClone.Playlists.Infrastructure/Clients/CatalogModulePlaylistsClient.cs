using MediatR;
using SpotifyClone.Playlists.Application.Abstractions.Clients;
using SpotifyClone.Shared.BuildingBlocks.Application.Results;
using SpotifyClone.Shared.Kernel.Contracts.Catalog;
using SpotifyClone.Shared.ModuleRequests.Catalog.Tracks;

namespace SpotifyClone.Playlists.Infrastructure.Clients;

/// <summary>Sends module requests to Catalog in process.</summary>
internal sealed class CatalogModulePlaylistsClient(
    ISender sender)
    : ICatalogModulePlaylistsClient
{
    private readonly ISender _sender = sender;

    public async Task<IEnumerable<TrackSharedDto>> GetAllTracksAsync(
        CancellationToken cancellationToken = default)
    {
        Result<IReadOnlyList<TrackSharedDto>> result = await _sender.Send(
            new ListAllTracksModuleRequest(), cancellationToken);

        return result.IsSuccess ? result.Value : [];
    }
}
