using MediatR;
using SpotifyClone.Catalog.Application.Features.Artists.Queries;
using SpotifyClone.Catalog.Application.Features.Artists.Queries.GetDetails;
using SpotifyClone.Catalog.Application.Features.Tracks.Queries;
using SpotifyClone.Catalog.Application.Features.Tracks.Queries.ListIdsByArtist;
using SpotifyClone.Shared.BuildingBlocks.Application.Results;
using SpotifyClone.Streaming.Application.Features.Playback.Queries;
using SpotifyClone.Streaming.Application.Features.Playback.Queries.ListMostPlayed;

namespace SpotifyClone.Api.Extensions;

/// <summary>Questions that take more than one module to answer, asked by more than one controller.</summary>
internal static class MediatorExtensions
{
    /// <summary>
    /// An Artist's published Tracks, the most played first. Ones nobody has played yet come
    /// after them, the last released first.
    /// </summary>
    public static async Task<Result<IReadOnlyList<Guid>>> GetArtistTopTrackIdsAsync(
        this IMediator mediator,
        Guid artistId,
        int limit,
        CancellationToken cancellationToken = default)
    {
        Result<ArtistDetails> artistResult = await mediator.Send(
            new GetArtistDetailsQuery(artistId), cancellationToken);
        if (artistResult.IsFailure)
        {
            return Result.Failure<IReadOnlyList<Guid>>(artistResult.Errors);
        }

        Result<ArtistTrackIdList> tracksResult = await mediator.Send(
            new ListTrackIdsByArtistQuery(artistId), cancellationToken);
        if (tracksResult.IsFailure)
        {
            return Result.Failure<IReadOnlyList<Guid>>(tracksResult.Errors);
        }

        IReadOnlyList<Guid> trackIds = tracksResult.Value.TrackIds;

        Result<TrackPlaysList> playsResult = await mediator.Send(
            new ListMostPlayedTracksQuery(limit, trackIds), cancellationToken);
        if (playsResult.IsFailure)
        {
            return Result.Failure<IReadOnlyList<Guid>>(playsResult.Errors);
        }

        return playsResult.Value.Tracks
            .Select(t => t.TrackId)
            .Union(trackIds)
            .Take(limit)
            .ToList();
    }
}
