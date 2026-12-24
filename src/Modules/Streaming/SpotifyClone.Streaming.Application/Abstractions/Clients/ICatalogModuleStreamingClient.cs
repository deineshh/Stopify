using SpotifyClone.Shared.BuildingBlocks.Application.Results;
using SpotifyClone.Shared.ModuleRequests.Catalog.Tracks;

namespace SpotifyClone.Streaming.Application.Abstractions.Clients;

public interface ICatalogModuleStreamingClient
{
    Task<Result<IReadOnlyList<SimilarTrackModuleDto>>> FindSimilarTracksAsync(
        Guid trackId,
        int limit,
        CancellationToken cancellationToken = default);
}
