using SpotifyClone.Catalog.Application.Abstractions.Data;
using SpotifyClone.Catalog.Domain.Aggregates.Artists.ValueObjects;
using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Queries;
using SpotifyClone.Shared.BuildingBlocks.Application.Results;

namespace SpotifyClone.Catalog.Application.Features.Tracks.Queries.ListIdsByArtist;

internal sealed class ListTrackIdsByArtistQueryHandler(
    ITrackReadService trackReadService)
    : IQueryHandler<ListTrackIdsByArtistQuery, TrackIdList>
{
    private readonly ITrackReadService _trackReadService = trackReadService;

    public async Task<Result<TrackIdList>> Handle(
        ListTrackIdsByArtistQuery request,
        CancellationToken cancellationToken)
    {
        IReadOnlyList<Guid> trackIds = await _trackReadService.GetPublishedIdsByArtistAsync(
            ArtistId.From(request.ArtistId), cancellationToken);

        return new TrackIdList(trackIds);
    }
}
