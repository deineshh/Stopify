using System.Text.Json;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SpotifyClone.Accounts.Application.Features.Accounts.Queries;
using SpotifyClone.Accounts.Application.Features.Accounts.Queries.List;
using SpotifyClone.Api.Contracts.v1.Library.FollowedUsers.List;
using SpotifyClone.Api.Mappers;
using SpotifyClone.Library.Application.Features.FollowedUsers.Queries;
using SpotifyClone.Library.Application.Features.FollowedUsers.Queries.ListFollowed;
using SpotifyClone.Library.Application.Features.FollowedUsers.Queries.ListFollowers;
using SpotifyClone.Shared.BuildingBlocks.Application.Pagination;
using SpotifyClone.Shared.BuildingBlocks.Application.Results;

namespace SpotifyClone.Api.Controllers.Library;

[Tags("Library Module")]
[Route("api/v1/users/{userId:guid}")]
public sealed class UserFollowsController(IMediator mediator)
    : ApiController(mediator)
{
    [EndpointSummary("List the Users a User follows")]
    [EndpointDescription("Returns the Users somebody follows, the last followed first, with pagination support.")]
    [ProducesResponseType(typeof(IEnumerable<FollowedUserResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    [AllowAnonymous]
    [HttpGet("following")]
    public async Task<ActionResult<IEnumerable<FollowedUserResponse>>> ListFollowed(
        [FromRoute] Guid userId,
        [FromQuery] PaginationParams pagination,
        CancellationToken cancellationToken = default)
        => await WithUsersAsync(
            await Mediator.Send(new ListFollowedUsersQuery(userId, pagination), cancellationToken),
            cancellationToken);

    [EndpointSummary("List the followers of a User")]
    [EndpointDescription("Returns the Users who follow somebody, the newest first, with pagination support.")]
    [ProducesResponseType(typeof(IEnumerable<FollowedUserResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    [AllowAnonymous]
    [HttpGet("followers")]
    public async Task<ActionResult<IEnumerable<FollowedUserResponse>>> ListFollowers(
        [FromRoute] Guid userId,
        [FromQuery] PaginationParams pagination,
        CancellationToken cancellationToken = default)
        => await WithUsersAsync(
            await Mediator.Send(new ListFollowersQuery(userId, pagination), cancellationToken),
            cancellationToken);

    /// <summary>Library only knows the IDs; the names and photos come from Accounts.</summary>
    private async Task<ActionResult<IEnumerable<FollowedUserResponse>>> WithUsersAsync(
        Result<FollowedUserList> followsResult,
        CancellationToken cancellationToken)
    {
        if (followsResult.IsFailure)
        {
            ProblemDetails problemDetails = ResultToProblemDetailsMapper.MapToProblemDetails(
                followsResult,
                HttpContext);

            return new ObjectResult(problemDetails) { StatusCode = problemDetails.Status };
        }

        PagedList<FollowedUserSummary> follows = followsResult.Value.Users;

        UserList users = new(new PagedList<UserSummary>());
        if (follows.Items.Count > 0)
        {
            Result<UserList> usersResult = await Mediator.Send(
                new ListUsersQuery(
                    new UserFilterParams(Ids: follows.Items.Select(f => f.UserId)),
                    new PaginationParams { PageSize = follows.Items.Count }),
                cancellationToken);
            if (usersResult.IsFailure)
            {
                ProblemDetails problemDetails = ResultToProblemDetailsMapper.MapToProblemDetails(
                    usersResult,
                    HttpContext);

                return new ObjectResult(problemDetails) { StatusCode = problemDetails.Status };
            }

            users = usersResult.Value;
        }

        Response.Headers.Append("X-Pagination", JsonSerializer.Serialize(new
        {
            page = follows.Page,
            pageSize = follows.PageSize,
            hasPreviousPage = follows.HasPreviousPage,
            hasNextPage = follows.HasNextPage,
            totalCount = follows.TotalCount,
        }));

        var usersById = users.Users.Items.ToDictionary(u => u.Id);

        return Ok(follows.Items
            .Where(f => usersById.ContainsKey(f.UserId))
            .Select(f => new FollowedUserResponse(usersById[f.UserId], f.FollowedAtUtc))
            .ToList());
    }
}
