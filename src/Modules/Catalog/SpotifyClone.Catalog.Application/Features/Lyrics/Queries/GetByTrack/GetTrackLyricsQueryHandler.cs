using SpotifyClone.Catalog.Application.Abstractions.Data;
using SpotifyClone.Catalog.Application.Errors;
using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Queries;
using SpotifyClone.Shared.BuildingBlocks.Application.Results;
using SpotifyClone.Shared.Kernel.IDs;

namespace SpotifyClone.Catalog.Application.Features.Lyrics.Queries.GetByTrack;

internal sealed class GetTrackLyricsQueryHandler(
    ITrackLyricsReadService trackLyricsReadService,
    ITrackReadService trackReadService)
    : IQueryHandler<GetTrackLyricsQuery, TrackLyricsDetails>
{
    private readonly ITrackLyricsReadService _trackLyricsReadService = trackLyricsReadService;
    private readonly ITrackReadService _trackReadService = trackReadService;

    public async Task<Result<TrackLyricsDetails>> Handle(
        GetTrackLyricsQuery request,
        CancellationToken cancellationToken)
    {
        var trackId = TrackId.From(request.TrackId);

        TrackLyricsDetails? lyrics = await _trackLyricsReadService.GetDetailsAsync(
            trackId, cancellationToken);
        if (lyrics is not null)
        {
            return lyrics;
        }

        bool trackExists = await _trackReadService.ExistsAsync(trackId, cancellationToken);

        return Result.Failure<TrackLyricsDetails>(trackExists ? LyricsErrors.NotFound : TrackErrors.NotFound);
    }
}
