using SpotifyClone.Catalog.Application.Abstractions.Data;
using SpotifyClone.Catalog.Application.Features.Albums.Queries;
using SpotifyClone.Catalog.Application.Features.Tracks.Queries;
using SpotifyClone.Catalog.Domain.Aggregates.Tracks.Enums;
using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Queries;
using SpotifyClone.Shared.BuildingBlocks.Application.Results;
using SpotifyClone.Shared.Kernel.Contracts.Catalog;
using SpotifyClone.Shared.ModuleRequests.Catalog.Tracks;

namespace SpotifyClone.Catalog.Application.ModuleRequests.Tracks;

internal sealed class ListAllTracksModuleRequestHandler(
    ITrackReadService trackReadService,
    IAlbumReadService albumReadService)
    : IQueryHandler<ListAllTracksModuleRequest, IReadOnlyList<TrackSharedDto>>
{
    private readonly ITrackReadService _trackReadService = trackReadService;
    private readonly IAlbumReadService _albumReadService = albumReadService;

    public async Task<Result<IReadOnlyList<TrackSharedDto>>> Handle(
        ListAllTracksModuleRequest request,
        CancellationToken cancellationToken)
    {
        IEnumerable<TrackSummary> tracks = await _trackReadService.GetAllAsync(cancellationToken);
        IEnumerable<AlbumSummary> albums = await _albumReadService.GetAllAsync(cancellationToken);

        var covers = albums.ToDictionary(a => a.Id, a => a.Cover?.ImageId);

        return Result.Success<IReadOnlyList<TrackSharedDto>>([.. tracks
            .Select(t => new TrackSharedDto(
                t.Id,
                t.Title,
                t.ContainsExplicitContent,
                t.ReleaseDateUtc,
                t.Status == TrackStatus.Published.Value,
                t.AlbumId is null ? null : covers.GetValueOrDefault(t.AlbumId.Value),
                t.AlbumId,
                t.MainArtists.Select(ma => ma.Id),
                t.FeaturedArtists.Select(fa => fa.Id),
                t.Genres,
                t.Moods))]);
    }
}
