using System.ComponentModel.DataAnnotations;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SpotifyClone.Api.Extensions;
using SpotifyClone.Api.Mappers;
using SpotifyClone.Catalog.Application.Features.Albums.Queries;
using SpotifyClone.Catalog.Application.Features.Albums.Queries.List;
using SpotifyClone.Catalog.Application.Features.Tracks.Queries;
using SpotifyClone.Shared.BuildingBlocks.Application.Auth;
using SpotifyClone.Shared.BuildingBlocks.Application.Pagination;
using SpotifyClone.Shared.BuildingBlocks.Application.Results;
using SpotifyClone.Streaming.Application.Features.Mixes.Queries;
using SpotifyClone.Streaming.Application.Features.Mixes.Queries.List;
using SpotifyClone.Streaming.Domain.Services;

namespace SpotifyClone.Api.Controllers.Streaming;

[Route("api/v1/me/recommendations")]
public sealed class RecommendationsController(IMediator mediator)
    : ApiController(mediator)
{
    private const int MaxLimit = 50;

    [EndpointSummary("List recommended Albums")]
    [EndpointDescription("Returns Albums with songs the current User has never played that are like the ones they do. They change every day. Empty until the User has played a few songs.")]
    [ProducesResponseType(typeof(IEnumerable<AlbumSummary>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    [Authorize(Roles = UserRoles.Listener)]
    [HttpGet("albums")]
    public async Task<ActionResult<IEnumerable<AlbumSummary>>> ListAlbums(
        [FromQuery, Range(1, MaxLimit)] int limit = 10,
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

        // The songs to discover say what to recommend.
        Result<IReadOnlyList<TrackSummary>> tracksResult = await Mediator.GetPublishedTracksAsync(
            [.. mixesResult.Value.Mixes.Where(m => m.Type == MixType.Discover).SelectMany(m => m.TrackIds)],
            cancellationToken);
        if (tracksResult.IsFailure)
        {
            ProblemDetails problemDetails = ResultToProblemDetailsMapper.MapToProblemDetails(
                tracksResult, HttpContext);
            return new ObjectResult(problemDetails) { StatusCode = problemDetails.Status };
        }

        List<Guid> albumIds = [.. tracksResult.Value.Select(t => t.AlbumId).OfType<Guid>().Distinct().Take(limit)];
        if (albumIds.Count == 0)
        {
            return Ok(Array.Empty<AlbumSummary>());
        }

        Result<AlbumList> albumsResult = await Mediator.Send(
            new ListAlbumsQuery(
                new AlbumFilterParams(Ids: albumIds),
                new PaginationParams { PageSize = albumIds.Count }),
            cancellationToken);
        if (albumsResult.IsFailure)
        {
            ProblemDetails problemDetails = ResultToProblemDetailsMapper.MapToProblemDetails(
                albumsResult, HttpContext);
            return new ObjectResult(problemDetails) { StatusCode = problemDetails.Status };
        }

        return Ok(albumsResult.Value.Albums.Items
            .OrderBy(a => albumIds.IndexOf(a.Id))
            .ToList());
    }
}
