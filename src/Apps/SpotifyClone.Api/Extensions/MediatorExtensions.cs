using MediatR;
using SpotifyClone.Catalog.Application.Features.Artists.Queries;
using SpotifyClone.Catalog.Application.Features.Artists.Queries.GetDetails;
using SpotifyClone.Catalog.Application.Features.Tracks.Queries;
using SpotifyClone.Catalog.Application.Features.Tracks.Queries.ListByIds;
using SpotifyClone.Catalog.Application.Features.Tracks.Queries.ListIdsByArtist;
using SpotifyClone.Catalog.Application.Features.Tracks.Queries.ListIdsByGenre;
using SpotifyClone.Catalog.Application.Features.Tracks.Queries.ListIdsByMood;
using SpotifyClone.Catalog.Domain.Aggregates.Artists.Enums;
using SpotifyClone.Catalog.Domain.Aggregates.Tracks.Enums;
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

        Result<TrackIdList> tracksResult = await mediator.Send(
            new ListTrackIdsByArtistQuery(artistId), cancellationToken);

        return await mediator.OrderByPlaysAsync(tracksResult, limit, cancellationToken);
    }

    /// <summary>A Genre's published Tracks, in the same order as an Artist's.</summary>
    public static async Task<Result<IReadOnlyList<Guid>>> GetGenreTopTrackIdsAsync(
        this IMediator mediator,
        Guid genreId,
        int limit,
        CancellationToken cancellationToken = default)
    {
        Result<TrackIdList> tracksResult = await mediator.Send(
            new ListTrackIdsByGenreQuery(genreId), cancellationToken);

        return await mediator.OrderByPlaysAsync(tracksResult, limit, cancellationToken);
    }

    /// <summary>A Mood's published Tracks, in the same order as an Artist's.</summary>
    public static async Task<Result<IReadOnlyList<Guid>>> GetMoodTopTrackIdsAsync(
        this IMediator mediator,
        Guid moodId,
        int limit,
        CancellationToken cancellationToken = default)
    {
        Result<TrackIdList> tracksResult = await mediator.Send(
            new ListTrackIdsByMoodQuery(moodId), cancellationToken);

        return await mediator.OrderByPlaysAsync(tracksResult, limit, cancellationToken);
    }

    /// <summary>The published Tracks in the order of the IDs, without the ones of banned Artists.</summary>
    public static async Task<Result<IReadOnlyList<TrackSummary>>> GetPublishedTracksAsync(
        this IMediator mediator,
        IReadOnlyList<Guid> trackIds,
        CancellationToken cancellationToken = default)
    {
        if (trackIds.Count == 0)
        {
            return Result.Success<IReadOnlyList<TrackSummary>>([]);
        }

        Result<TrackList> tracksResult = await mediator.Send(
            new ListTracksByIdsQuery(trackIds), cancellationToken);
        if (tracksResult.IsFailure)
        {
            return Result.Failure<IReadOnlyList<TrackSummary>>(tracksResult.Errors);
        }

        return tracksResult.Value.Tracks.Items
            .Where(t => t.Status == TrackStatus.Published.Value)
            .Where(t => !t.MainArtists.Any(a => a.Status == ArtistStatus.Banned.Value))
            .ToList();
    }

    private static async Task<Result<IReadOnlyList<Guid>>> OrderByPlaysAsync(
        this IMediator mediator,
        Result<TrackIdList> tracksResult,
        int limit,
        CancellationToken cancellationToken = default)
    {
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
