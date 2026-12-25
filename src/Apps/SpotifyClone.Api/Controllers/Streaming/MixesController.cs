using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SpotifyClone.Api.Contracts.v1.Streaming.Mixes.GetMix;
using SpotifyClone.Api.Contracts.v1.Streaming.Mixes.ListMixes;
using SpotifyClone.Api.Extensions;
using SpotifyClone.Api.Mappers;
using SpotifyClone.Catalog.Application.Features.Albums.Queries;
using SpotifyClone.Catalog.Application.Features.Albums.Queries.List;
using SpotifyClone.Catalog.Application.Features.Tracks.Queries;
using SpotifyClone.Catalog.Application.Models;
using SpotifyClone.Shared.BuildingBlocks.Application.Auth;
using SpotifyClone.Shared.BuildingBlocks.Application.Pagination;
using SpotifyClone.Shared.BuildingBlocks.Application.Results;
using SpotifyClone.Streaming.Application.Features.Mixes.Queries;
using SpotifyClone.Streaming.Application.Features.Mixes.Queries.GetDetails;
using SpotifyClone.Streaming.Application.Features.Mixes.Queries.List;

namespace SpotifyClone.Api.Controllers.Streaming;

[Route("api/v1/me/mixes")]
public sealed class MixesController(IMediator mediator)
    : ApiController(mediator)
{
    /// <summary>A mix shows its first Artists and the cover of one of its first songs.</summary>
    private const int TracksToShow = 6;
    private const int ArtistsToShow = 3;

    [EndpointSummary("List Mixes")]
    [EndpointDescription("Returns the mixes made for the current User from what they listen to: daily mixes, what they have on repeat and songs to discover. They change every day. Empty until the User has played a few songs.")]
    [ProducesResponseType(typeof(IEnumerable<MixResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    [Authorize(Roles = UserRoles.Listener)]
    [HttpGet]
    public async Task<ActionResult<IEnumerable<MixResponse>>> List(
        CancellationToken cancellationToken = default)
    {
        Result<MixList> mixesResult = await Mediator.Send(
            new ListMixesQuery(),
            cancellationToken);
        if (mixesResult.IsFailure)
        {
            ProblemDetails problemDetails = ResultToProblemDetailsMapper.MapToProblemDetails(
                mixesResult, HttpContext);
            return new ObjectResult(problemDetails) { StatusCode = problemDetails.Status };
        }

        IReadOnlyList<MixDetails> mixes = mixesResult.Value.Mixes;

        Result<IReadOnlyList<TrackSummary>> tracksResult = await Mediator.GetPublishedTracksAsync(
            [.. mixes.SelectMany(m => m.TrackIds.Take(TracksToShow)).Distinct()],
            cancellationToken);
        if (tracksResult.IsFailure)
        {
            ProblemDetails problemDetails = ResultToProblemDetailsMapper.MapToProblemDetails(
                tracksResult, HttpContext);
            return new ObjectResult(problemDetails) { StatusCode = problemDetails.Status };
        }

        var tracks = tracksResult.Value.ToDictionary(t => t.Id);

        Result<Dictionary<Guid, ImageMetadataDetails>> coversResult = await GetCoversByAlbumIdAsync(
            tracksResult.Value, cancellationToken);
        if (coversResult.IsFailure)
        {
            ProblemDetails problemDetails = ResultToProblemDetailsMapper.MapToProblemDetails(
                coversResult, HttpContext);
            return new ObjectResult(problemDetails) { StatusCode = problemDetails.Status };
        }

        var usedCovers = new HashSet<ImageMetadataDetails>();

        return Ok(mixes
            .Select(mix =>
            {
                List<TrackSummary> firstTracks = [.. mix.TrackIds
                    .Take(TracksToShow)
                    .Where(tracks.ContainsKey)
                    .Select(id => tracks[id])];

                return new MixResponse(
                    mix.Id,
                    mix.Type.ToString(),
                    mix.Number,
                    [.. firstTracks.SelectMany(t => t.MainArtists).DistinctBy(a => a.Id).Take(ArtistsToShow)],
                    PickCover(firstTracks, coversResult.Value, usedCovers));
            })
            .Where(mix => mix.Artists.Any())
            .ToList());
    }

    [EndpointSummary("Get Mix")]
    [EndpointDescription("Returns one of the current User's mixes with its songs. Its ID stays the same when the songs change.")]
    [ProducesResponseType(typeof(GetMixResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    [Authorize(Roles = UserRoles.Listener)]
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<GetMixResponse>> GetDetails(
        [FromRoute] Guid id,
        CancellationToken cancellationToken = default)
    {
        Result<MixDetails> mixResult = await Mediator.Send(
            new GetMixDetailsQuery(id),
            cancellationToken);
        if (mixResult.IsFailure)
        {
            ProblemDetails problemDetails = ResultToProblemDetailsMapper.MapToProblemDetails(
                mixResult, HttpContext);
            return new ObjectResult(problemDetails) { StatusCode = problemDetails.Status };
        }

        Result<IReadOnlyList<TrackSummary>> tracksResult = await Mediator.GetPublishedTracksAsync(
            mixResult.Value.TrackIds, cancellationToken);
        if (tracksResult.IsFailure)
        {
            ProblemDetails problemDetails = ResultToProblemDetailsMapper.MapToProblemDetails(
                tracksResult, HttpContext);
            return new ObjectResult(problemDetails) { StatusCode = problemDetails.Status };
        }

        return Ok(new GetMixResponse(
            mixResult.Value.Id,
            mixResult.Value.Type.ToString(),
            mixResult.Value.Number,
            tracksResult.Value));
    }

    private async Task<Result<Dictionary<Guid, ImageMetadataDetails>>> GetCoversByAlbumIdAsync(
        IEnumerable<TrackSummary> tracks,
        CancellationToken cancellationToken = default)
    {
        List<Guid> albumIds = [.. tracks.Select(t => t.AlbumId).OfType<Guid>().Distinct()];
        if (albumIds.Count == 0)
        {
            return new Dictionary<Guid, ImageMetadataDetails>();
        }

        Result<AlbumList> albumsResult = await Mediator.Send(
            new ListAlbumsQuery(
                new AlbumFilterParams(Ids: albumIds),
                new PaginationParams { PageSize = albumIds.Count }),
            cancellationToken);
        if (albumsResult.IsFailure)
        {
            return Result.Failure<Dictionary<Guid, ImageMetadataDetails>>(albumsResult.Errors);
        }

        return albumsResult.Value.Albums.Items
            .Where(a => a.Cover is not null)
            .ToDictionary(a => a.Id, a => a.Cover!);
    }

    /// <summary>The first cover that no other mix has, so they don't look the same.</summary>
    private static ImageMetadataDetails? PickCover(
        IEnumerable<TrackSummary> tracks,
        Dictionary<Guid, ImageMetadataDetails> coversByAlbumId,
        HashSet<ImageMetadataDetails> usedCovers)
    {
        List<ImageMetadataDetails> covers = [.. tracks
            .Where(t => t.AlbumId is not null && coversByAlbumId.ContainsKey(t.AlbumId.Value))
            .Select(t => coversByAlbumId[t.AlbumId!.Value])];

        return covers.Find(usedCovers.Add) ?? covers.FirstOrDefault();
    }
}
