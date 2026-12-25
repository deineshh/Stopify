using SpotifyClone.Catalog.Application.Abstractions.Data;
using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Queries;
using SpotifyClone.Shared.BuildingBlocks.Application.Results;
using SpotifyClone.Shared.Kernel.IDs;

namespace SpotifyClone.Catalog.Application.Features.Lyrics.Queries.ListByTracks;

/// <summary>The lyrics of these tracks, in any order. Tracks without lyrics are left out.</summary>
internal sealed class ListTrackLyricsQueryHandler(
    ITrackLyricsReadService trackLyricsReadService)
    : IQueryHandler<ListTrackLyricsQuery, IReadOnlyList<TrackLyricsDetails>>
{
    private readonly ITrackLyricsReadService _trackLyricsReadService = trackLyricsReadService;

    public async Task<Result<IReadOnlyList<TrackLyricsDetails>>> Handle(
        ListTrackLyricsQuery request,
        CancellationToken cancellationToken)
    {
        IReadOnlyList<TrackLyricsDetails> lyrics = await _trackLyricsReadService.GetAllByTracksAsync(
            [.. request.TrackIds.Distinct().Select(TrackId.From)],
            cancellationToken);

        return Result.Success(lyrics);
    }
}
