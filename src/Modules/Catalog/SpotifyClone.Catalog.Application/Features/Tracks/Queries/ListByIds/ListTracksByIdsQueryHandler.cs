using SpotifyClone.Catalog.Application.Abstractions.Data;
using SpotifyClone.Catalog.Application.Errors;
using SpotifyClone.Catalog.Application.Features.Artists.Queries;
using SpotifyClone.Catalog.Domain.Aggregates.Artists.ValueObjects;
using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Primitives;
using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Queries;
using SpotifyClone.Shared.BuildingBlocks.Application.Auth;
using SpotifyClone.Shared.BuildingBlocks.Application.Pagination;
using SpotifyClone.Shared.BuildingBlocks.Application.Results;
using SpotifyClone.Shared.Kernel.IDs;

namespace SpotifyClone.Catalog.Application.Features.Tracks.Queries.ListByIds;

internal sealed class ListTracksByIdsQueryHandler(
    ITrackReadService trackReadService,
    IArtistReadService artistReadService,
    ICurrentUser currentUser)
    : IQueryHandler<ListTracksByIdsQuery, TrackList>
{
    private readonly ITrackReadService _trackReadService = trackReadService;
    private readonly IArtistReadService _artistReadService = artistReadService;
    private readonly ICurrentUser _currentUser = currentUser;

    public async Task<Result<TrackList>> Handle(
        ListTracksByIdsQuery request,
        CancellationToken cancellationToken)
    {
        List<Guid> requestedIds = [.. request.TrackIds];

        IEnumerable<TrackSummary> tracks = await _trackReadService.GetAllByIdsAsync(
            requestedIds.Select(id => TrackId.From(id)), cancellationToken);
        if (tracks is null)
        {
            return Result.Failure<TrackList>(TrackErrors.NotFound);
        }

        // The database returns them in any order: give them back in the order asked for
        // (a playback queue or a playlist depends on it). Unknown IDs are left out.
        var tracksById = tracks.ToDictionary(t => t.Id);
        List<TrackSummary> ordered = [.. requestedIds
            .Where(tracksById.ContainsKey)
            .Select(id => tracksById[id])];

        var artistIds = ordered
            .SelectMany(t => t.MainArtists.Concat(t.FeaturedArtists))
            .Distinct()
            .Select(a => ArtistId.From(a.Id))
            .ToList();

        IEnumerable<ArtistSummary> artists = await _artistReadService.GetAllByIdsAsync(
            artistIds, cancellationToken);

        if (!_currentUser.IsAuthenticated &&
            !artists.Any(a => a.OwnerId == _currentUser.Id) &&
            _currentUser.IsInRole(UserRoles.Admin))
        {
            return Result.Failure<TrackList>(TrackErrors.NotOwned);
        }

        // One page holding the whole list.
        return new TrackList(new PagedList<TrackSummary>(
            ordered, count: ordered.Count, page: 1, pageSize: ordered.Count));
    }
}
