using System.Text.Json;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SpotifyClone.Api.Contracts.v1.Library.SavedAlbums.List;
using SpotifyClone.Api.Mappers;
using SpotifyClone.Catalog.Application.Features.Albums.Queries;
using SpotifyClone.Catalog.Application.Features.Albums.Queries.GetDetails;
using SpotifyClone.Catalog.Application.Features.Albums.Queries.List;
using SpotifyClone.Library.Application.Features.SavedAlbums.Commands.Remove;
using SpotifyClone.Library.Application.Features.SavedAlbums.Commands.Save;
using SpotifyClone.Library.Application.Features.SavedAlbums.Queries;
using SpotifyClone.Library.Application.Features.SavedAlbums.Queries.List;
using SpotifyClone.Shared.BuildingBlocks.Application.Auth;
using SpotifyClone.Shared.BuildingBlocks.Application.Pagination;
using SpotifyClone.Shared.BuildingBlocks.Application.Results;

namespace SpotifyClone.Api.Controllers.Library;

[Tags("Library Module")]
[Route("api/v1/me/albums")]
public sealed class CurrentUserAlbumsController(IMediator mediator)
    : ApiController(mediator)
{
    [EndpointSummary("List Saved Albums")]
    [EndpointDescription("Returns the Albums the current User saved, the last saved first, with pagination support. Albums the User can't see (unpublished, deleted) are left out of the page but still count in X-Pagination.")]
    [ProducesResponseType(typeof(IEnumerable<SavedAlbumResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    [Authorize(Roles = UserRoles.Listener)]
    [HttpGet]
    public async Task<ActionResult<IEnumerable<SavedAlbumResponse>>> List(
        [FromQuery] PaginationParams pagination,
        CancellationToken cancellationToken = default)
    {
        Result<SavedAlbumList> savedAlbumsResult = await Mediator.Send(
            new ListSavedAlbumsQuery(pagination),
            cancellationToken);
        if (savedAlbumsResult.IsFailure)
        {
            ProblemDetails problemDetails = ResultToProblemDetailsMapper.MapToProblemDetails(
                savedAlbumsResult,
                HttpContext);

            return new ObjectResult(problemDetails) { StatusCode = problemDetails.Status };
        }

        PagedList<SavedAlbumSummary> savedAlbums = savedAlbumsResult.Value.SavedAlbums;

        AlbumList albums = new(new PagedList<AlbumSummary>());
        if (savedAlbums.Items.Count > 0)
        {
            Result<AlbumList> albumsResult = await Mediator.Send(
                new ListAlbumsQuery(
                    new AlbumFilterParams(Ids: savedAlbums.Items.Select(s => s.AlbumId)),
                    new PaginationParams { PageSize = savedAlbums.Items.Count }),
                cancellationToken);
            if (albumsResult.IsFailure)
            {
                ProblemDetails problemDetails = ResultToProblemDetailsMapper.MapToProblemDetails(
                    albumsResult,
                    HttpContext);

                return new ObjectResult(problemDetails) { StatusCode = problemDetails.Status };
            }

            albums = albumsResult.Value;
        }

        Response.Headers.Append("X-Pagination", JsonSerializer.Serialize(new
        {
            page = savedAlbums.Page,
            pageSize = savedAlbums.PageSize,
            hasPreviousPage = savedAlbums.HasPreviousPage,
            hasNextPage = savedAlbums.HasNextPage,
            totalCount = savedAlbums.TotalCount,
        }));

        var albumsById = albums.Albums.Items.ToDictionary(a => a.Id);

        return Ok(savedAlbums.Items
            .Where(s => albumsById.ContainsKey(s.AlbumId))
            .Select(s => new SavedAlbumResponse(albumsById[s.AlbumId], s.SavedAtUtc))
            .ToList());
    }

    [EndpointSummary("Save Album")]
    [EndpointDescription("Saves an Album to the current User's library. Saving it again changes nothing.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    [Authorize(Roles = UserRoles.Listener)]
    [HttpPut("{albumId:guid}")]
    public async Task<ActionResult> Save(
        [FromRoute] Guid albumId,
        CancellationToken cancellationToken = default)
    {
        Result<AlbumDetails> albumResult = await Mediator.Send(
            new GetAlbumDetailsQuery(albumId),
            cancellationToken);
        if (albumResult.IsFailure)
        {
            ProblemDetails problemDetails = ResultToProblemDetailsMapper.MapToProblemDetails(
                albumResult,
                HttpContext);

            return new ObjectResult(problemDetails) { StatusCode = problemDetails.Status };
        }

        Result<SaveAlbumCommandResult> result = await Mediator.Send(
            new SaveAlbumCommand(albumId),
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

    [EndpointSummary("Remove Saved Album")]
    [EndpointDescription("Removes an Album from the current User's library, even one that can't be seen anymore. Removing an Album that isn't saved changes nothing.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    [Authorize(Roles = UserRoles.Listener)]
    [HttpDelete("{albumId:guid}")]
    public async Task<ActionResult> Remove(
        [FromRoute] Guid albumId,
        CancellationToken cancellationToken = default)
    {
        Result<RemoveSavedAlbumCommandResult> result = await Mediator.Send(
            new RemoveSavedAlbumCommand(albumId),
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
