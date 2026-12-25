using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SpotifyClone.Accounts.Application.Features.Accounts.Queries;
using SpotifyClone.Accounts.Application.Features.Accounts.Queries.GetProfileDetails;
using SpotifyClone.Accounts.Application.Features.Accounts.Queries.ListSharingActivity;
using SpotifyClone.Api.Contracts.v1.Library.FollowedUsers.ListActivity;
using SpotifyClone.Api.Extensions;
using SpotifyClone.Api.Mappers;
using SpotifyClone.Catalog.Application.Features.Tracks.Queries;
using SpotifyClone.Library.Application.Features.FollowedUsers.Commands.Follow;
using SpotifyClone.Library.Application.Features.FollowedUsers.Commands.Unfollow;
using SpotifyClone.Library.Application.Features.FollowedUsers.Queries;
using SpotifyClone.Library.Application.Features.FollowedUsers.Queries.ListFollowedIds;
using SpotifyClone.Shared.BuildingBlocks.Application.Auth;
using SpotifyClone.Shared.BuildingBlocks.Application.Results;
using SpotifyClone.Streaming.Application.Features.Playback.Queries;
using SpotifyClone.Streaming.Application.Features.Playback.Queries.ListActivity;

namespace SpotifyClone.Api.Controllers.Library;

[Tags("Library Module")]
[Route("api/v1/me/following/users")]
public sealed class CurrentUserFollowedUsersController(IMediator mediator)
    : ApiController(mediator)
{
    [EndpointSummary("List what Followed Users listen to")]
    [EndpointDescription("Returns what the Users the current User follows play right now or have played last (in the last 30 days): who is listening first, at most 50. Only Users who share their listening activity are listed.")]
    [ProducesResponseType(typeof(IEnumerable<FollowedUserActivityResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    [Authorize(Roles = UserRoles.Listener)]
    [HttpGet("activity")]
    public async Task<ActionResult<IEnumerable<FollowedUserActivityResponse>>> ListActivity(
        CancellationToken cancellationToken = default)
    {
        Result<FollowedUserIds> followedUsersResult = await Mediator.Send(
            new ListFollowedUserIdsQuery(),
            cancellationToken);
        if (followedUsersResult.IsFailure)
        {
            ProblemDetails problemDetails = ResultToProblemDetailsMapper.MapToProblemDetails(
                followedUsersResult,
                HttpContext);

            return new ObjectResult(problemDetails) { StatusCode = problemDetails.Status };
        }

        // Who doesn't share it is left out before anybody looks at what they listen to.
        Result<UsersSharingActivity> usersResult = await Mediator.Send(
            new ListUsersSharingActivityQuery(followedUsersResult.Value.UserIds),
            cancellationToken);
        if (usersResult.IsFailure)
        {
            ProblemDetails problemDetails = ResultToProblemDetailsMapper.MapToProblemDetails(
                usersResult,
                HttpContext);

            return new ObjectResult(problemDetails) { StatusCode = problemDetails.Status };
        }

        var usersById = usersResult.Value.Users.ToDictionary(u => u.Id);

        Result<UserActivityList> activityResult = await Mediator.Send(
            new ListUserActivityQuery([.. usersById.Keys]),
            cancellationToken);
        if (activityResult.IsFailure)
        {
            ProblemDetails problemDetails = ResultToProblemDetailsMapper.MapToProblemDetails(
                activityResult,
                HttpContext);

            return new ObjectResult(problemDetails) { StatusCode = problemDetails.Status };
        }

        IReadOnlyList<UserActivitySummary> activities = activityResult.Value.Activities;

        Result<IReadOnlyList<TrackSummary>> tracksResult = await Mediator.GetPublishedTracksAsync(
            [.. activities.Select(a => a.TrackId).Distinct()],
            cancellationToken);
        if (tracksResult.IsFailure)
        {
            ProblemDetails problemDetails = ResultToProblemDetailsMapper.MapToProblemDetails(
                tracksResult,
                HttpContext);

            return new ObjectResult(problemDetails) { StatusCode = problemDetails.Status };
        }

        var tracksById = tracksResult.Value.ToDictionary(t => t.Id);

        return Ok(activities
            .Where(a => tracksById.ContainsKey(a.TrackId))
            .Select(a => new FollowedUserActivityResponse(
                usersById[a.UserId],
                tracksById[a.TrackId],
                a.PlayedAtUtc,
                a.IsPlaying))
            .ToList());
    }

    [EndpointSummary("Follow User")]
    [EndpointDescription("Adds another User to the ones the current User follows. Following them again changes nothing.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    [Authorize(Roles = UserRoles.Listener)]
    [HttpPut("{userId:guid}")]
    public async Task<ActionResult> Follow(
        [FromRoute] Guid userId,
        CancellationToken cancellationToken = default)
    {
        Result<UserProfileDetails> userResult = await Mediator.Send(
            new GetUserProfileDetailsQuery(userId),
            cancellationToken);
        if (userResult.IsFailure)
        {
            ProblemDetails problemDetails = ResultToProblemDetailsMapper.MapToProblemDetails(
                userResult,
                HttpContext);

            return new ObjectResult(problemDetails) { StatusCode = problemDetails.Status };
        }

        Result<FollowUserCommandResult> result = await Mediator.Send(
            new FollowUserCommand(userId),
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

    [EndpointSummary("Unfollow User")]
    [EndpointDescription("Removes a User from the ones the current User follows. Unfollowing a User who isn't followed changes nothing.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    [Authorize(Roles = UserRoles.Listener)]
    [HttpDelete("{userId:guid}")]
    public async Task<ActionResult> Unfollow(
        [FromRoute] Guid userId,
        CancellationToken cancellationToken = default)
    {
        Result<UnfollowUserCommandResult> result = await Mediator.Send(
            new UnfollowUserCommand(userId),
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
