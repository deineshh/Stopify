using System.Text.Json;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SpotifyClone.Api.Contracts.v1.Library.SavedPlaylists.List;
using SpotifyClone.Api.Mappers;
using SpotifyClone.Library.Application.Features.SavedPlaylists.Commands.Remove;
using SpotifyClone.Library.Application.Features.SavedPlaylists.Commands.Save;
using SpotifyClone.Library.Application.Features.SavedPlaylists.Queries;
using SpotifyClone.Library.Application.Features.SavedPlaylists.Queries.List;
using SpotifyClone.Playlists.Application.Features.Playlists.Queries;
using SpotifyClone.Playlists.Application.Features.Playlists.Queries.GetDetails;
using SpotifyClone.Playlists.Application.Features.Playlists.Queries.List;
using SpotifyClone.Shared.BuildingBlocks.Application.Auth;
using SpotifyClone.Shared.BuildingBlocks.Application.Pagination;
using SpotifyClone.Shared.BuildingBlocks.Application.Results;

namespace SpotifyClone.Api.Controllers.Library;

[Tags("Library Module")]
[Route("api/v1/me/playlists/saved")]
public sealed class CurrentUserSavedPlaylistsController(IMediator mediator)
    : ApiController(mediator)
{
    [EndpointSummary("List Saved Playlists")]
    [EndpointDescription("Returns the Playlists the current User saved, the last saved first, with pagination support. Playlists the User can't see (private, deleted) are left out of the page but still count in X-Pagination.")]
    [ProducesResponseType(typeof(IEnumerable<SavedPlaylistResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    [Authorize(Roles = UserRoles.Listener)]
    [HttpGet]
    public async Task<ActionResult<IEnumerable<SavedPlaylistResponse>>> List(
        [FromQuery] PaginationParams pagination,
        CancellationToken cancellationToken = default)
    {
        Result<SavedPlaylistList> savedPlaylistsResult = await Mediator.Send(
            new ListSavedPlaylistsQuery(pagination),
            cancellationToken);
        if (savedPlaylistsResult.IsFailure)
        {
            ProblemDetails problemDetails = ResultToProblemDetailsMapper.MapToProblemDetails(
                savedPlaylistsResult,
                HttpContext);

            return new ObjectResult(problemDetails) { StatusCode = problemDetails.Status };
        }

        PagedList<SavedPlaylistSummary> savedPlaylists = savedPlaylistsResult.Value.SavedPlaylists;

        PlaylistList playlists = new(new PagedList<PlaylistSummary>());
        if (savedPlaylists.Items.Count > 0)
        {
            Result<PlaylistList> playlistsResult = await Mediator.Send(
                new ListPlaylistsQuery(
                    new PlaylistFilterParams(Ids: savedPlaylists.Items.Select(s => s.PlaylistId)),
                    new PaginationParams { PageSize = savedPlaylists.Items.Count }),
                cancellationToken);
            if (playlistsResult.IsFailure)
            {
                ProblemDetails problemDetails = ResultToProblemDetailsMapper.MapToProblemDetails(
                    playlistsResult,
                    HttpContext);

                return new ObjectResult(problemDetails) { StatusCode = problemDetails.Status };
            }

            playlists = playlistsResult.Value;
        }

        Response.Headers.Append("X-Pagination", JsonSerializer.Serialize(new
        {
            page = savedPlaylists.Page,
            pageSize = savedPlaylists.PageSize,
            hasPreviousPage = savedPlaylists.HasPreviousPage,
            hasNextPage = savedPlaylists.HasNextPage,
            totalCount = savedPlaylists.TotalCount,
        }));

        var playlistsById = playlists.Playlists.Items.ToDictionary(p => p.Id);

        return Ok(savedPlaylists.Items
            .Where(s => playlistsById.ContainsKey(s.PlaylistId))
            .Select(s => new SavedPlaylistResponse(playlistsById[s.PlaylistId], s.SavedAtUtc))
            .ToList());
    }

    [EndpointSummary("Save Playlist")]
    [EndpointDescription("Saves a Playlist to the current User's library. Saving it again changes nothing.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    [Authorize(Roles = UserRoles.Listener)]
    [HttpPut("{playlistId:guid}")]
    public async Task<ActionResult> Save(
        [FromRoute] Guid playlistId,
        CancellationToken cancellationToken = default)
    {
        Result<PlaylistDetails> playlistResult = await Mediator.Send(
            new GetPlaylistDetailsQuery(playlistId),
            cancellationToken);
        if (playlistResult.IsFailure)
        {
            ProblemDetails problemDetails = ResultToProblemDetailsMapper.MapToProblemDetails(
                playlistResult,
                HttpContext);

            return new ObjectResult(problemDetails) { StatusCode = problemDetails.Status };
        }

        Result<SavePlaylistCommandResult> result = await Mediator.Send(
            new SavePlaylistCommand(playlistId),
            cancellationToken);
        if (result.IsFailure)
        {
            ProblemDetails problemDetails = ResultToProblemDetailsMapper.MapToProblemDetails(
                result,
                HttpContext);

            return new ObjectResult(problemDetails) { StatusCode = problemDetails.Status };
        }

        return NoContent();
    }

    [EndpointSummary("Remove Saved Playlist")]
    [EndpointDescription("Removes a Playlist from the current User's library, even one that can't be seen anymore. Removing a Playlist that isn't saved changes nothing.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    [Authorize(Roles = UserRoles.Listener)]
    [HttpDelete("{playlistId:guid}")]
    public async Task<ActionResult> Remove(
        [FromRoute] Guid playlistId,
        CancellationToken cancellationToken = default)
    {
        Result<RemoveSavedPlaylistCommandResult> result = await Mediator.Send(
            new RemoveSavedPlaylistCommand(playlistId),
            cancellationToken);
        if (result.IsFailure)
        {
            ProblemDetails problemDetails = ResultToProblemDetailsMapper.MapToProblemDetails(
                result,
                HttpContext);

            return new ObjectResult(problemDetails) { StatusCode = problemDetails.Status };
        }

        return NoContent();
    }
}
