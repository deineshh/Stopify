using System.Text.Json;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SpotifyClone.Api.Contracts.v1.Library.FollowedArtists.List;
using SpotifyClone.Api.Mappers;
using SpotifyClone.Catalog.Application.Features.Albums.Queries;
using SpotifyClone.Catalog.Application.Features.Albums.Queries.ListNewReleases;
using SpotifyClone.Catalog.Application.Features.Artists.Queries;
using SpotifyClone.Catalog.Application.Features.Artists.Queries.GetDetails;
using SpotifyClone.Catalog.Application.Features.Artists.Queries.List;
using SpotifyClone.Library.Application.Features.FollowedArtists.Commands.Follow;
using SpotifyClone.Library.Application.Features.FollowedArtists.Commands.Unfollow;
using SpotifyClone.Library.Application.Features.FollowedArtists.Queries;
using SpotifyClone.Library.Application.Features.FollowedArtists.Queries.List;
using SpotifyClone.Library.Application.Features.FollowedArtists.Queries.ListIds;
using SpotifyClone.Shared.BuildingBlocks.Application.Auth;
using SpotifyClone.Shared.BuildingBlocks.Application.Pagination;
using SpotifyClone.Shared.BuildingBlocks.Application.Results;

namespace SpotifyClone.Api.Controllers.Library;

[Tags("Library Module")]
[Route("api/v1/me/following/artists")]
public sealed class CurrentUserFollowedArtistsController(IMediator mediator)
    : ApiController(mediator)
{
    [EndpointSummary("List Followed Artists")]
    [EndpointDescription("Returns the Artists the current User follows, the last followed first, with pagination support. Artists the User can't see (banned, deleted) are left out of the page but still count in X-Pagination.")]
    [ProducesResponseType(typeof(IEnumerable<FollowedArtistResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    [Authorize(Roles = UserRoles.Listener)]
    [HttpGet]
    public async Task<ActionResult<IEnumerable<FollowedArtistResponse>>> List(
        [FromQuery] PaginationParams pagination,
        CancellationToken cancellationToken = default)
    {
        Result<FollowedArtistList> followedArtistsResult = await Mediator.Send(
            new ListFollowedArtistsQuery(pagination),
            cancellationToken);
        if (followedArtistsResult.IsFailure)
        {
            ProblemDetails problemDetails = ResultToProblemDetailsMapper.MapToProblemDetails(
                followedArtistsResult,
                HttpContext);

            return new ObjectResult(problemDetails) { StatusCode = problemDetails.Status };
        }

        PagedList<FollowedArtistSummary> followedArtists = followedArtistsResult.Value.FollowedArtists;

        ArtistList artists = new(new PagedList<ArtistSummary>());
        if (followedArtists.Items.Count > 0)
        {
            Result<ArtistList> artistsResult = await Mediator.Send(
                new ListArtistsQuery(
                    new ArtistFilterParams(Ids: followedArtists.Items.Select(f => f.ArtistId)),
                    new PaginationParams { PageSize = followedArtists.Items.Count }),
                cancellationToken);
            if (artistsResult.IsFailure)
            {
                ProblemDetails problemDetails = ResultToProblemDetailsMapper.MapToProblemDetails(
                    artistsResult,
                    HttpContext);

                return new ObjectResult(problemDetails) { StatusCode = problemDetails.Status };
            }

            artists = artistsResult.Value;
        }

        Response.Headers.Append("X-Pagination", JsonSerializer.Serialize(new
        {
            page = followedArtists.Page,
            pageSize = followedArtists.PageSize,
            hasPreviousPage = followedArtists.HasPreviousPage,
            hasNextPage = followedArtists.HasNextPage,
            totalCount = followedArtists.TotalCount,
        }));

        var artistsById = artists.Artists.Items.ToDictionary(a => a.Id);

        return Ok(followedArtists.Items
            .Where(f => artistsById.ContainsKey(f.ArtistId))
            .Select(f => new FollowedArtistResponse(artistsById[f.ArtistId], f.FollowedAtUtc))
            .ToList());
    }

    [EndpointSummary("List new releases of Followed Artists")]
    [EndpointDescription("Returns the Albums that the Artists the current User follows have released in the last 90 days, the newest first, with pagination support.")]
    [ProducesResponseType(typeof(IEnumerable<AlbumSummary>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    [Authorize(Roles = UserRoles.Listener)]
    [HttpGet("releases")]
    public async Task<ActionResult<IEnumerable<AlbumSummary>>> ListReleases(
        [FromQuery] PaginationParams pagination,
        CancellationToken cancellationToken = default)
    {
        Result<FollowedArtistIds> followedArtistsResult = await Mediator.Send(
            new ListFollowedArtistIdsQuery(),
            cancellationToken);
        if (followedArtistsResult.IsFailure)
        {
            ProblemDetails problemDetails = ResultToProblemDetailsMapper.MapToProblemDetails(
                followedArtistsResult,
                HttpContext);

            return new ObjectResult(problemDetails) { StatusCode = problemDetails.Status };
        }

        Result<AlbumList> releasesResult = await Mediator.Send(
            new ListNewReleasesQuery(followedArtistsResult.Value.ArtistIds, pagination),
            cancellationToken);
        if (releasesResult.IsFailure)
        {
            ProblemDetails problemDetails = ResultToProblemDetailsMapper.MapToProblemDetails(
                releasesResult,
                HttpContext);

            return new ObjectResult(problemDetails) { StatusCode = problemDetails.Status };
        }

        PagedList<AlbumSummary> releases = releasesResult.Value.Albums;

        Response.Headers.Append("X-Pagination", JsonSerializer.Serialize(new
        {
            page = releases.Page,
            pageSize = releases.PageSize,
            hasPreviousPage = releases.HasPreviousPage,
            hasNextPage = releases.HasNextPage,
            totalCount = releases.TotalCount,
        }));

        return Ok(releases.Items);
    }

    [EndpointSummary("Follow Artist")]
    [EndpointDescription("Adds an Artist to the ones the current User follows. Following them again changes nothing.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    [Authorize(Roles = UserRoles.Listener)]
    [HttpPut("{artistId:guid}")]
    public async Task<ActionResult> Follow(
        [FromRoute] Guid artistId,
        CancellationToken cancellationToken = default)
    {
        Result<ArtistDetails> artistResult = await Mediator.Send(
            new GetArtistDetailsQuery(artistId),
            cancellationToken);
        if (artistResult.IsFailure)
        {
            ProblemDetails problemDetails = ResultToProblemDetailsMapper.MapToProblemDetails(
                artistResult,
                HttpContext);

            return new ObjectResult(problemDetails) { StatusCode = problemDetails.Status };
        }

        Result<FollowArtistCommandResult> result = await Mediator.Send(
            new FollowArtistCommand(artistId),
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

    [EndpointSummary("Unfollow Artist")]
    [EndpointDescription("Removes an Artist from the ones the current User follows, even one that can't be seen anymore. Unfollowing an Artist who isn't followed changes nothing.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    [Authorize(Roles = UserRoles.Listener)]
    [HttpDelete("{artistId:guid}")]
    public async Task<ActionResult> Unfollow(
        [FromRoute] Guid artistId,
        CancellationToken cancellationToken = default)
    {
        Result<UnfollowArtistCommandResult> result = await Mediator.Send(
            new UnfollowArtistCommand(artistId),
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
