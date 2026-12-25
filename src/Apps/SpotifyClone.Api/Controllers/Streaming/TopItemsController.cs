using System.ComponentModel.DataAnnotations;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SpotifyClone.Api.Extensions;
using SpotifyClone.Api.Mappers;
using SpotifyClone.Catalog.Application.Features.Artists.Queries;
using SpotifyClone.Catalog.Application.Features.Tracks.Queries;
using SpotifyClone.Shared.BuildingBlocks.Application.Auth;
using SpotifyClone.Shared.BuildingBlocks.Application.Results;
using SpotifyClone.Streaming.Application.Features.Playback.Queries;
using SpotifyClone.Streaming.Application.Features.Playback.Queries.ListTop;

namespace SpotifyClone.Api.Controllers.Streaming;

[Route("api/v1/me/top")]
public sealed class TopItemsController(IMediator mediator)
    : ApiController(mediator)
{
    private const int MaxLimit = 50;

    /// <summary>A User's top Artists are the ones of their most played songs; the ones below this don't add up to much.</summary>
    private const int TracksInTopArtists = 200;

    [EndpointSummary("List the current User's top Tracks")]
    [EndpointDescription("Returns the Tracks the current User has played the most in the last four weeks.")]
    [ProducesResponseType(typeof(IEnumerable<TrackSummary>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    [Authorize(Roles = UserRoles.Listener)]
    [HttpGet("tracks")]
    public async Task<ActionResult<IEnumerable<TrackSummary>>> ListTracks(
        [FromQuery, Range(1, MaxLimit)] int limit = 10,
        CancellationToken cancellationToken = default)
    {
        Result<TrackPlaysList> playsResult = await Mediator.Send(
            new ListTopTracksQuery(limit),
            cancellationToken);
        if (playsResult.IsFailure)
        {
            ProblemDetails problemDetails = ResultToProblemDetailsMapper.MapToProblemDetails(
                playsResult, HttpContext);
            return new ObjectResult(problemDetails) { StatusCode = problemDetails.Status };
        }

        Result<IReadOnlyList<TrackSummary>> tracksResult = await Mediator.GetPublishedTracksAsync(
            [.. playsResult.Value.Tracks.Select(t => t.TrackId)],
            cancellationToken);
        if (tracksResult.IsFailure)
        {
            ProblemDetails problemDetails = ResultToProblemDetailsMapper.MapToProblemDetails(
                tracksResult, HttpContext);
            return new ObjectResult(problemDetails) { StatusCode = problemDetails.Status };
        }

        return Ok(tracksResult.Value);
    }

    [EndpointSummary("List the current User's top Artists")]
    [EndpointDescription("Returns the Artists the current User has listened to the most in the last four weeks.")]
    [ProducesResponseType(typeof(IEnumerable<ArtistSummary>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    [Authorize(Roles = UserRoles.Listener)]
    [HttpGet("artists")]
    public async Task<ActionResult<IEnumerable<ArtistSummary>>> ListArtists(
        [FromQuery, Range(1, MaxLimit)] int limit = 10,
        CancellationToken cancellationToken = default)
    {
        Result<TrackPlaysList> playsResult = await Mediator.Send(
            new ListTopTracksQuery(TracksInTopArtists),
            cancellationToken);
        if (playsResult.IsFailure)
        {
            ProblemDetails problemDetails = ResultToProblemDetailsMapper.MapToProblemDetails(
                playsResult, HttpContext);
            return new ObjectResult(problemDetails) { StatusCode = problemDetails.Status };
        }

        Result<IReadOnlyList<TrackSummary>> tracksResult = await Mediator.GetPublishedTracksAsync(
            [.. playsResult.Value.Tracks.Select(t => t.TrackId)],
            cancellationToken);
        if (tracksResult.IsFailure)
        {
            ProblemDetails problemDetails = ResultToProblemDetailsMapper.MapToProblemDetails(
                tracksResult, HttpContext);
            return new ObjectResult(problemDetails) { StatusCode = problemDetails.Status };
        }

        var plays = playsResult.Value.Tracks.ToDictionary(t => t.TrackId, t => t.RecentPlays);

        return Ok(tracksResult.Value
            .SelectMany(t => t.MainArtists, (track, artist) => (Artist: artist, Plays: plays[track.Id]))
            .GroupBy(x => x.Artist.Id)
            .OrderByDescending(g => g.Sum(x => x.Plays))
            .Take(limit)
            .Select(g => g.First().Artist)
            .ToList());
    }
}
