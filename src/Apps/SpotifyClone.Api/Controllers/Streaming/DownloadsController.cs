using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SpotifyClone.Api.Extensions;
using SpotifyClone.Api.Mappers;
using SpotifyClone.Catalog.Application.Features.Tracks.Queries;
using SpotifyClone.Shared.BuildingBlocks.Application.Auth;
using SpotifyClone.Shared.BuildingBlocks.Application.Results;
using SpotifyClone.Streaming.Application.Features.Downloads.Queries;
using SpotifyClone.Streaming.Application.Features.Downloads.Queries.List;

namespace SpotifyClone.Api.Controllers.Streaming;

[Route("api/v1/me/downloads")]
public sealed class DownloadsController(IMediator mediator)
    : ApiController(mediator)
{
    private const int MaxBatchSize = 100;

    [EndpointSummary("List what's needed to download Tracks")]
    [EndpointDescription("Returns the HLS playlist of each of these Tracks in the given quality, and until when a device may play them without asking again. Tracks that aren't available are left out. Only for Premium.")]
    [ProducesResponseType(typeof(TrackDownloadList), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    [Authorize(Roles = UserRoles.Listener)]
    [HttpGet("tracks")]
    public async Task<ActionResult<TrackDownloadList>> ListTracks(
        [FromQuery] Guid[] ids,
        [FromQuery] DownloadQuality quality = DownloadQuality.High,
        CancellationToken cancellationToken = default)
    {
        if (ids.Length > MaxBatchSize)
        {
            return Problem(
                statusCode: StatusCodes.Status400BadRequest,
                title: "Too many track IDs.",
                detail: $"Ask for at most {MaxBatchSize} tracks at a time.");
        }

        Result<IReadOnlyList<TrackSummary>> tracksResult = await Mediator.GetPublishedTracksAsync(
            ids, cancellationToken);
        if (tracksResult.IsFailure)
        {
            ProblemDetails problemDetails = ResultToProblemDetailsMapper.MapToProblemDetails(
                tracksResult, HttpContext);
            return new ObjectResult(problemDetails) { StatusCode = problemDetails.Status };
        }

        Result<TrackDownloadList> downloadsResult = await Mediator.Send(
            new ListTrackDownloadsQuery([.. tracksResult.Value.Select(t => t.Id)], quality),
            cancellationToken);
        if (downloadsResult.IsFailure)
        {
            ProblemDetails problemDetails = ResultToProblemDetailsMapper.MapToProblemDetails(
                downloadsResult, HttpContext);
            return new ObjectResult(problemDetails) { StatusCode = problemDetails.Status };
        }

        return Ok(downloadsResult.Value);
    }
}
