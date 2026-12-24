using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SpotifyClone.Api.Contracts.v1.Catalog.Artists.AddGalleryImage;
using SpotifyClone.Api.Contracts.v1.Catalog.Artists.Create;
using SpotifyClone.Api.Contracts.v1.Catalog.Artists.EditProfile;
using SpotifyClone.Api.Contracts.v1.Catalog.Artists.LinkNewAvatar;
using SpotifyClone.Api.Contracts.v1.Catalog.Artists.LinkNewBanner;
using SpotifyClone.Api.Extensions;
using SpotifyClone.Api.Mappers;
using SpotifyClone.Catalog.Application.Features.Artists.Commands.AddGalleryImage;
using SpotifyClone.Catalog.Application.Features.Artists.Commands.Create;
using SpotifyClone.Catalog.Application.Features.Artists.Commands.EditProfile;
using SpotifyClone.Catalog.Application.Features.Artists.Commands.LinkNewAvatar;
using SpotifyClone.Catalog.Application.Features.Artists.Commands.LinkNewBanner;
using SpotifyClone.Catalog.Application.Features.Artists.Commands.RemoveGalleryImageFromArtist;
using SpotifyClone.Catalog.Application.Features.Artists.Commands.UnlinkAvatar;
using SpotifyClone.Catalog.Application.Features.Artists.Commands.UnlinkBanner;
using SpotifyClone.Catalog.Application.Features.Artists.Queries;
using SpotifyClone.Catalog.Application.Features.Artists.Queries.GetDetails;
using SpotifyClone.Catalog.Application.Features.Artists.Queries.List;
using SpotifyClone.Catalog.Application.Features.Tracks.Queries;
using SpotifyClone.Catalog.Application.Features.Tracks.Queries.ListByIds;
using SpotifyClone.Catalog.Domain.Aggregates.Artists.Enums;
using SpotifyClone.Catalog.Domain.Aggregates.Tracks.Enums;
using SpotifyClone.Shared.BuildingBlocks.Application.Auth;
using SpotifyClone.Shared.BuildingBlocks.Application.Pagination;
using SpotifyClone.Shared.BuildingBlocks.Application.Results;
using SpotifyClone.Streaming.Application.Features.Playback.Queries;
using SpotifyClone.Streaming.Application.Features.Playback.Queries.ListMostPlayed;

namespace SpotifyClone.Api.Controllers.Catalog.Artists;

[Tags("Catalog Module")]
[Route("api/v1/artists")]
public sealed class ArtistsController(IMediator mediator)
    : ApiController(mediator)
{
    /// <summary>What <c>limit</c> can ask for at most.</summary>
    private const int MaxLimit = 100;

    /// <summary>Artists are popular for their most played songs; the ones below this don't add up to much.</summary>
    private const int TracksInPopularity = 500;

    [EndpointSummary("List Artists")]
    [EndpointDescription("Returns a list of Artists with pagination support.")]
    [ProducesResponseType(typeof(ArtistList), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    [AllowAnonymous]
    [HttpGet]
    public async Task<ActionResult<ArtistList>> List(
        [FromQuery] ArtistFilterParams filters,
        [FromQuery] PaginationParams pagination,
        CancellationToken cancellationToken = default)
    {
        Result<ArtistList> result = await Mediator.Send(
            new ListArtistsQuery(filters, pagination),
            cancellationToken);
        if (result.IsFailure)
        {
            ProblemDetails problemDetails = ResultToProblemDetailsMapper.MapToProblemDetails(
                result,
                HttpContext);

            return new ObjectResult(problemDetails) { StatusCode = problemDetails.Status };
        }

        Response.Headers.Append("X-Pagination", JsonSerializer.Serialize(new
        {
            page = result.Value.Artists.Page,
            pageSize = result.Value.Artists.PageSize,
            hasPreviousPage = result.Value.Artists.HasPreviousPage,
            hasNextPage = result.Value.Artists.HasNextPage,
            totalCount = result.Value.Artists.TotalCount,
        }));

        return Ok(result.Value.Artists.Items);
    }

    [EndpointSummary("Get Artist Details")]
    [EndpointDescription("Returns all the necessary Artist details.")]
    [ProducesResponseType(typeof(ArtistDetails), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    [AllowAnonymous]
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ArtistDetails>> GetDetails(
        [FromRoute] Guid id,
        CancellationToken cancellationToken = default)
    {
        Result<ArtistDetails> result = await Mediator.Send(
            new GetArtistDetailsQuery(id),
            cancellationToken);
        if (result.IsFailure)
        {
            ProblemDetails problemDetails = ResultToProblemDetailsMapper.MapToProblemDetails(
                result,
                HttpContext);

            return new ObjectResult(problemDetails) { StatusCode = problemDetails.Status };
        }

        return Ok(result.Value);
    }

    [EndpointSummary("List popular Artists")]
    [EndpointDescription("Returns the Artists whose Tracks are played the most, lately first and then of all time. " +
        "Artists nobody has played are left out, so there can be fewer than the limit.")]
    [ProducesResponseType(typeof(IEnumerable<ArtistSummary>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    [AllowAnonymous]
    [HttpGet("popular")]
    public async Task<ActionResult<IEnumerable<ArtistSummary>>> ListPopular(
        [FromQuery, Range(1, MaxLimit)] int limit = 10,
        CancellationToken cancellationToken = default)
    {
        Result<TrackPlaysList> playsResult = await Mediator.Send(
            new ListMostPlayedTracksQuery(TracksInPopularity),
            cancellationToken);
        if (playsResult.IsFailure)
        {
            ProblemDetails problemDetails = ResultToProblemDetailsMapper.MapToProblemDetails(
                playsResult,
                HttpContext);

            return new ObjectResult(problemDetails) { StatusCode = problemDetails.Status };
        }

        if (playsResult.Value.Tracks.Count == 0)
        {
            return Ok(Array.Empty<ArtistSummary>());
        }

        Result<TrackList> tracksResult = await Mediator.Send(
            new ListTracksByIdsQuery(playsResult.Value.Tracks.Select(t => t.TrackId)),
            cancellationToken);
        if (tracksResult.IsFailure)
        {
            ProblemDetails problemDetails = ResultToProblemDetailsMapper.MapToProblemDetails(
                tracksResult,
                HttpContext);

            return new ObjectResult(problemDetails) { StatusCode = problemDetails.Status };
        }

        var plays = playsResult.Value.Tracks.ToDictionary(t => t.TrackId);

        return Ok(tracksResult.Value.Tracks.Items
            .Where(t => t.Status == TrackStatus.Published.Value)
            .SelectMany(t => t.MainArtists, (track, artist) => (Artist: artist, Plays: plays[track.Id]))
            .Where(x => x.Artist.Status != ArtistStatus.Banned.Value)
            .GroupBy(x => x.Artist.Id)
            .OrderByDescending(g => g.Sum(x => x.Plays.RecentPlays))
            .ThenByDescending(g => g.Sum(x => x.Plays.TotalPlays))
            .Take(limit)
            .Select(g => g.First().Artist)
            .ToList());
    }

    [EndpointSummary("List an Artist's top Tracks")]
    [EndpointDescription("Returns the published Tracks of an Artist, the most played first: lately, then of all time. " +
        "Ones nobody has played come last, the newest first.")]
    [ProducesResponseType(typeof(IEnumerable<TrackSummary>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    [AllowAnonymous]
    [HttpGet("{id:guid}/top-tracks")]
    public async Task<ActionResult<IEnumerable<TrackSummary>>> ListTopTracks(
        [FromRoute] Guid id,
        [FromQuery, Range(1, MaxLimit)] int limit = 10,
        CancellationToken cancellationToken = default)
    {
        Result<IReadOnlyList<Guid>> trackIdsResult = await Mediator.GetArtistTopTrackIdsAsync(
            id, limit, cancellationToken);
        if (trackIdsResult.IsFailure)
        {
            ProblemDetails problemDetails = ResultToProblemDetailsMapper.MapToProblemDetails(
                trackIdsResult,
                HttpContext);

            return new ObjectResult(problemDetails) { StatusCode = problemDetails.Status };
        }

        if (trackIdsResult.Value.Count == 0)
        {
            return Ok(Array.Empty<TrackSummary>());
        }

        Result<TrackList> tracksResult = await Mediator.Send(
            new ListTracksByIdsQuery(trackIdsResult.Value),
            cancellationToken);
        if (tracksResult.IsFailure)
        {
            ProblemDetails problemDetails = ResultToProblemDetailsMapper.MapToProblemDetails(
                tracksResult,
                HttpContext);

            return new ObjectResult(problemDetails) { StatusCode = problemDetails.Status };
        }

        return Ok(tracksResult.Value.Tracks.Items);
    }

    [EndpointSummary("Create Artist")]
    [EndpointDescription("Creates an Artist in a non-verified state. " +
        "Note: Non-verified artists cannot have custom bio, banner or gallery.")]
    [ProducesResponseType(typeof(CreateArtistResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    [Authorize(Roles = UserRoles.Creator)]
    [HttpPost]
    public async Task<ActionResult<CreateArtistResponse>> Create(
        [FromBody] CreateArtistRequest request,
        CancellationToken cancellationToken = default)
    {
        Result<CreateArtistCommandResult> createResult = await Mediator.Send(
            new CreateArtistCommand(
                request.Name),
            cancellationToken);
        if (createResult.IsFailure)
        {
            ProblemDetails problemDetails = ResultToProblemDetailsMapper.MapToProblemDetails(
                createResult,
                HttpContext);

            return new ObjectResult(problemDetails) { StatusCode = problemDetails.Status };
        }

        CreateArtistCommandResult createResultData = createResult.Value;

        return CreatedAtAction(nameof(GetDetails),
            new { id = createResultData.ArtistId },
            new CreateArtistResponse(
                createResultData.ArtistId));
    }

    [EndpointSummary("Link Artist to new avatar image")]
    [EndpointDescription("Links an Artist to a new avatar image.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    [Authorize(Roles = UserRoles.Creator)]
    [HttpPut("{id:guid}/avatar")]
    public async Task<ActionResult> LinkNewAvatarImage(
        [FromRoute] Guid id,
        [FromBody] LinkNewAvatarToArtistRequest request,
        CancellationToken cancellationToken = default)
    {
        Result<LinkNewAvatarToArtistCommandResult> result = await Mediator.Send(
            new LinkNewAvatarToArtistCommand(
                id,
                request.ImageId,
                request.ImageWidth,
                request.ImageHeight,
                request.ImageFileType,
                request.ImageSizeInBytes),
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

    [EndpointSummary("Unlink Artist from avatar image")]
    [EndpointDescription("Unlinks an Artist from it's avatar image.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    [Authorize(Roles = UserRoles.Creator)]
    [HttpDelete("{id:guid}/avatar")]
    public async Task<ActionResult> UnlinkAvatarImage(
        [FromRoute] Guid id,
        CancellationToken cancellationToken = default)
    {
        Result<UnlinkAvatarFromArtistCommandResult> result = await Mediator.Send(
            new UnlinkAvatarFromArtistCommand(id),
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

    [EndpointSummary("Link Artist to new banner image")]
    [EndpointDescription("Links an Artist to a new banner image.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    [Authorize(Roles = UserRoles.Creator)]
    [HttpPut("{id:guid}/banner")]
    public async Task<ActionResult> LinkNewBannerImage(
        [FromRoute] Guid id,
        [FromBody] LinkNewBannerToArtistRequest request,
        CancellationToken cancellationToken = default)
    {
        Result<LinkNewBannerToArtistCommandResult> result = await Mediator.Send(
            new LinkNewBannerToArtistCommand(
                id,
                request.ImageId,
                request.ImageWidth,
                request.ImageHeight,
                request.ImageFileType,
                request.ImageSizeInBytes),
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

    [EndpointSummary("Unlink Artist from banner image")]
    [EndpointDescription("Unlinks an Artist from it's banner image.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    [Authorize(Roles = UserRoles.Creator)]
    [HttpDelete("{id:guid}/banner")]
    public async Task<ActionResult> UnlinkBannerImage(
        [FromRoute] Guid id,
        CancellationToken cancellationToken = default)
    {
        Result<UnlinkBannerFromArtistCommandResult> result = await Mediator.Send(
            new UnlinkBannerFromArtistCommand(id),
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

    [EndpointSummary("Edit Artist profile")]
    [EndpointDescription("Edits an Artist's profile info.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    [Authorize(Roles = UserRoles.Creator)]
    [HttpPut("{id:guid}/profile")]
    public async Task<ActionResult> EditProfile(
        [FromRoute] Guid id,
        [FromBody] EditArtistProfileRequest request,
        CancellationToken cancellationToken = default)
    {
        Result<EditArtistProfileCommandResult> result = await Mediator.Send(
            new EditArtistProfileCommand(
                id,
                request.Name,
                request.Bio),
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

    [EndpointSummary("Add image to Artist's gallery")]
    [EndpointDescription("Adds an image to a verified artist's gallery.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    [Authorize(Roles = UserRoles.Creator)]
    [HttpPost("{id:guid}/gallery")]
    public async Task<ActionResult> AddGalleryImage(
        [FromRoute] Guid id,
        [FromBody] AddGalleryImageToArtistRequest request,
        CancellationToken cancellationToken = default)
    {
        Result<AddGalleryImageToArtistCommandResult> result = await Mediator.Send(
            new AddGalleryImageToArtistCommand(
                id,
                request.ImageId,
                request.ImageWidth,
                request.ImageHeight,
                request.ImageFileType,
                request.ImageSizeInBytes),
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

    [EndpointSummary("Remove image from Artist's gallery")]
    [EndpointDescription("Removes an image from a verified artist's gallery.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    [Authorize(Roles = UserRoles.Creator)]
    [HttpDelete("{id:guid}/gallery/{imageId:guid}")]
    public async Task<ActionResult> RemoveGalleryImage(
        [FromRoute] Guid id,
        [FromRoute] Guid imageId,
        CancellationToken cancellationToken = default)
    {
        Result<RemoveGalleryImageFromArtistCommandResult> result = await Mediator.Send(
            new RemoveGalleryImageFromArtistCommand(id, imageId),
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
