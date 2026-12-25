using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SpotifyClone.Accounts.Application.Features.Accounts.Queries;
using SpotifyClone.Accounts.Application.Features.Accounts.Queries.GetProfileDetails;
using SpotifyClone.Api.Mappers;
using SpotifyClone.Library.Application.Features.FollowedUsers.Commands.Follow;
using SpotifyClone.Library.Application.Features.FollowedUsers.Commands.Unfollow;
using SpotifyClone.Shared.BuildingBlocks.Application.Auth;
using SpotifyClone.Shared.BuildingBlocks.Application.Results;

namespace SpotifyClone.Api.Controllers.Library;

[Tags("Library Module")]
[Route("api/v1/me/following/users")]
public sealed class CurrentUserFollowedUsersController(IMediator mediator)
    : ApiController(mediator)
{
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
