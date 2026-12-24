using MediatR;
using SpotifyClone.Shared.BuildingBlocks.Application.Results;
using SpotifyClone.Shared.ModuleRequests.Catalog.Tracks;
using SpotifyClone.Streaming.Application.Abstractions.Clients;

namespace SpotifyClone.Streaming.Infrastructure.Clients;

/// <summary>Sends module requests to Catalog in process.</summary>
internal sealed class CatalogModuleStreamingClient(
    ISender sender)
    : ICatalogModuleStreamingClient
{
    private readonly ISender _sender = sender;

    public Task<Result<IReadOnlyList<SimilarTrackModuleDto>>> FindSimilarTracksAsync(
        Guid trackId,
        int limit,
        CancellationToken cancellationToken = default)
        => _sender.Send(new FindSimilarTracksModuleRequest(trackId, limit), cancellationToken);
}
