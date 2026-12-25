using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SpotifyClone.Api.Contracts.v1.Catalog.Tracks.CorrectTitle;
using SpotifyClone.Api.Contracts.v1.Catalog.Tracks.Create;
using SpotifyClone.Api.Contracts.v1.Catalog.Tracks.UpdateFeaturedArtists;
using SpotifyClone.Api.Contracts.v1.Catalog.Tracks.UpdateGenres;
using SpotifyClone.Api.Contracts.v1.Catalog.Tracks.UpdateLyrics;
using SpotifyClone.Api.Contracts.v1.Catalog.Tracks.UpdateMainArtists;
using SpotifyClone.Api.Contracts.v1.Catalog.Tracks.UpdateMoods;
using SpotifyClone.Api.Mappers;
using SpotifyClone.Catalog.Application.Errors;
using SpotifyClone.Catalog.Application.Features.Lyrics.Commands.Delete;
using SpotifyClone.Catalog.Application.Features.Lyrics.Commands.Update;
using SpotifyClone.Catalog.Application.Features.Lyrics.Queries;
using SpotifyClone.Catalog.Application.Features.Lyrics.Queries.GetByTrack;
using SpotifyClone.Catalog.Application.Features.Lyrics.Queries.ListByTracks;
using SpotifyClone.Catalog.Application.Features.Lyrics.Queries.Suggest;
using SpotifyClone.Catalog.Application.Features.Tracks.Commands.CorrectTitle;
using SpotifyClone.Catalog.Application.Features.Tracks.Commands.Create;
using SpotifyClone.Catalog.Application.Features.Tracks.Commands.Delete;
using SpotifyClone.Catalog.Application.Features.Tracks.Commands.MarkAsExplicit;
using SpotifyClone.Catalog.Application.Features.Tracks.Commands.MarkAsNotExplicit;
using SpotifyClone.Catalog.Application.Features.Tracks.Commands.UnlinkFromAudioFile;
using SpotifyClone.Catalog.Application.Features.Tracks.Commands.UpdateFeaturedArtists;
using SpotifyClone.Catalog.Application.Features.Tracks.Commands.UpdateGenres;
using SpotifyClone.Catalog.Application.Features.Tracks.Commands.UpdateMainArtists;
using SpotifyClone.Catalog.Application.Features.Tracks.Commands.UpdateMoods;
using SpotifyClone.Catalog.Application.Features.Tracks.Queries;
using SpotifyClone.Catalog.Application.Features.Tracks.Queries.GetDetails;
using SpotifyClone.Catalog.Application.Features.Tracks.Queries.List;
using SpotifyClone.Catalog.Application.Features.Tracks.Queries.ListByIds;
using SpotifyClone.Catalog.Application.Features.Tracks.Queries.ListSimilar;
using SpotifyClone.Shared.BuildingBlocks.Application.Auth;
using SpotifyClone.Shared.BuildingBlocks.Application.Pagination;
using SpotifyClone.Shared.BuildingBlocks.Application.Results;

namespace SpotifyClone.Api.Controllers.Catalog.Tracks;

[Tags("Catalog Module")]
[Route("api/v1/tracks")]
public sealed class TracksController(IMediator mediator)
    : ApiController(mediator)
{
    private const int MaxBatchSize = 100;

    [EndpointSummary("List Tracks")]
    [EndpointDescription("Returns a list of Tracks with pagination support.")]
    [ProducesResponseType(typeof(TrackList), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    [AllowAnonymous]
    [HttpGet]
    public async Task<ActionResult<TrackList>> List(
        [FromQuery] TrackFilterParams filters,
        [FromQuery] PaginationParams pagination,
        CancellationToken cancellationToken = default)
    {
        Result<TrackList> result = await Mediator.Send(
            new ListTracksQuery(filters, pagination),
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
            page = result.Value.Tracks.Page,
            pageSize = result.Value.Tracks.PageSize,
            hasPreviousPage = result.Value.Tracks.HasPreviousPage,
            hasNextPage = result.Value.Tracks.HasNextPage,
            totalCount = result.Value.Tracks.TotalCount,
        }));

        return Ok(result.Value.Tracks.Items);
    }

    [EndpointSummary("List Tracks by IDs")]
    [EndpointDescription(
        "Returns the Tracks with these IDs (up to 100, as ?ids=…&ids=…) in the order given. " +
        "Unknown IDs are left out. For pages that show many songs at once, such as a playlist.")]
    [ProducesResponseType(typeof(IEnumerable<TrackSummary>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    [AllowAnonymous]
    [HttpGet("batch")]
    public async Task<ActionResult<IEnumerable<TrackSummary>>> ListByIds(
        [FromQuery] Guid[] ids,
        CancellationToken cancellationToken = default)
    {
        if (ids.Length > MaxBatchSize)
        {
            return Problem(
                statusCode: StatusCodes.Status400BadRequest,
                title: "Too many track IDs.",
                detail: $"Ask for at most {MaxBatchSize} tracks at a time.");
        }

        if (ids.Length == 0)
        {
            return Ok(Array.Empty<TrackSummary>());
        }

        Result<TrackList> result = await Mediator.Send(
            new ListTracksByIdsQuery(ids),
            cancellationToken);
        if (result.IsFailure)
        {
            ProblemDetails problemDetails = ResultToProblemDetailsMapper.MapToProblemDetails(
                result,
                HttpContext);

            return new ObjectResult(problemDetails) { StatusCode = problemDetails.Status };
        }

        return Ok(result.Value.Tracks.Items);
    }

    [EndpointSummary("Get Track Details")]
    [EndpointDescription("Returns all the necessary Track details.")]
    [ProducesResponseType(typeof(TrackDetails), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    [AllowAnonymous]
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<TrackDetails>> GetDetails(
        [FromRoute] Guid id,
        CancellationToken cancellationToken = default)
    {
        Result<TrackDetails> result = await Mediator.Send(
            new GetTrackDetailsQuery(id),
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

    [EndpointSummary("Create Track")]
    [EndpointDescription("Creates a Track in a Draft state.")]
    [ProducesResponseType(typeof(CreateTrackResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    [Authorize(Roles = UserRoles.Creator)]
    [HttpPost]
    public async Task<ActionResult<CreateTrackResponse>> Create(
        [FromBody] CreateTrackRequest request,
        CancellationToken cancellationToken = default)
    {
        Result<CreateTrackCommandResult> createResult = await Mediator.Send(
            new CreateTrackCommand(
                request.Title,
                request.ContainsExplicitContent,
                request.AlbumId,
                request.MainArtists,
                request.FeaturedArtists,
                request.Genres,
                request.Moods),
            cancellationToken);
        if (createResult.IsFailure)
        {
            ProblemDetails problemDetails = ResultToProblemDetailsMapper.MapToProblemDetails(
                createResult,
                HttpContext);

            return new ObjectResult(problemDetails) { StatusCode = problemDetails.Status };
        }

        CreateTrackCommandResult createResultData = createResult.Value;

        return CreatedAtAction(nameof(TracksController.GetDetails),
            new { id = createResultData.TrackId },
            new CreateTrackResponse(
                createResultData.TrackId));
    }

    [EndpointSummary("Update Track's main artists")]
    [EndpointDescription("Updates the list of track's main artists.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    [Authorize(Roles = UserRoles.Creator)]
    [HttpPut("{id:guid}/main-artists")]
    public async Task<ActionResult> UpdateMainArtists(
        [FromRoute] Guid id,
        [FromBody] UpdateTrackMainArtistsRequest request,
        CancellationToken cancellationToken = default)
    {
        Result<UpdateTrackMainArtistsCommandResult> result = await Mediator.Send(
            new UpdateTrackMainArtistsCommand(
                id,
                request.MainArtistIds),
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

    [EndpointSummary("Update Track's featured artists")]
    [EndpointDescription("Updates the list of track's featured artists.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    [Authorize(Roles = UserRoles.Creator)]
    [HttpPut("{id:guid}/feat-artists")]
    public async Task<ActionResult> UpdateFeaturedArtists(
        [FromRoute] Guid id,
        [FromBody] UpdateTrackFeaturedArtistsRequest request,
        CancellationToken cancellationToken = default)
    {
        Result<UpdateTrackFeaturedArtistsCommandResult> result = await Mediator.Send(
            new UpdateTrackFeaturedArtistsCommand(
                id,
                request.FeaturedArtistIds),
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

    [EndpointSummary("Update Track's genres")]
    [EndpointDescription("Updates the list of track's genres.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    [Authorize(Roles = UserRoles.Creator)]
    [HttpPut("{id:guid}/genres")]
    public async Task<ActionResult> UpdateGenres(
        [FromRoute] Guid id,
        [FromBody] UpdateTrackGenresRequest request,
        CancellationToken cancellationToken = default)
    {
        Result<UpdateTrackGenresCommandResult> result = await Mediator.Send(
            new UpdateTrackGenresCommand(
                id,
                request.GenreIds),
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

    [EndpointSummary("Update Track's moods")]
    [EndpointDescription("Updates the list of track's moods.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    [Authorize(Roles = UserRoles.Creator)]
    [HttpPut("{id:guid}/moods")]
    public async Task<ActionResult> UpdateMoods(
        [FromRoute] Guid id,
        [FromBody] UpdateTrackMoodsRequest request,
        CancellationToken cancellationToken = default)
    {
        Result<UpdateTrackMoodsCommandResult> result = await Mediator.Send(
            new UpdateTrackMoodsCommand(
                id,
                request.MoodIds),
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

    [EndpointSummary("Unlink Audio file")]
    [EndpointDescription("Unlinks the audio file from the Track if it's not yet published. " +
        "The Track will return to a Draft state. The audio content will be permanently deleted. " +
        "Note: This operation is eventually consistent; " +
        "the physical file deletion happens in the background.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    [Authorize(Roles = UserRoles.Creator)]
    [HttpPost("{id:guid}/unlink-audio-file")]
    public async Task<ActionResult> UnlinkFromAudioFile(
        [FromRoute] Guid id,
        CancellationToken cancellationToken = default)
    {
        Result<UnlinkTrackFromAudioFileCommandResult> result = await Mediator.Send(
            new UnlinkTrackFromAudioFileCommand(id),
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

    [EndpointSummary("Correct Track title")]
    [EndpointDescription("Corrects the track title.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    [Authorize(Roles = UserRoles.Creator)]
    [HttpPatch("{id:guid}/title")]
    public async Task<ActionResult> CorrectTitle(
        [FromRoute] Guid id,
        [FromBody] CorrectTrackTitleRequest request,
        CancellationToken cancellationToken = default)
    {
        Result<CorrectTrackTitleCommandResult> result = await Mediator.Send(
            new CorrectTrackTitleCommand(
                id,
                request.Title),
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

    [EndpointSummary("Mark Track as Explicit")]
    [EndpointDescription("Flags the track as containing explicit content.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    [Authorize(Roles = UserRoles.Creator)]
    [HttpPost("{id:guid}/explicit")]
    public async Task<ActionResult> MarkAsExplicit(
        [FromRoute] Guid id,
        CancellationToken cancellationToken = default)
    {
        Result<MarkTrackAsExplicitCommandResult> result = await Mediator.Send(
            new MarkTrackAsExplicitCommand(id),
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

    [EndpointSummary("Unmark Track as Explicit")]
    [EndpointDescription("Flags the track as containing NO explicit content.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    [Authorize(Roles = UserRoles.Creator)]
    [HttpDelete("{id:guid}/explicit")]
    public async Task<ActionResult> MarkAsNotExplicit(
        [FromRoute] Guid id,
        CancellationToken cancellationToken = default)
    {
        Result<MarkTrackAsNotExplicitCommandResult> result = await Mediator.Send(
            new MarkTrackAsNotExplicitCommand(id),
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

    [EndpointSummary("List related Tracks")]
    [EndpointDescription("Returns published Tracks with the same Artists, Genres or Moods, the most similar first.")]
    [ProducesResponseType(typeof(IEnumerable<TrackSummary>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    [AllowAnonymous]
    [HttpGet("{id:guid}/related")]
    public async Task<ActionResult<IEnumerable<TrackSummary>>> ListRelated(
        [FromRoute] Guid id,
        [FromQuery, Range(1, MaxBatchSize)] int limit = 20,
        CancellationToken cancellationToken = default)
    {
        Result<SimilarTrackList> similarResult = await Mediator.Send(
            new ListSimilarTracksQuery(id, limit),
            cancellationToken);
        if (similarResult.IsFailure)
        {
            ProblemDetails problemDetails = ResultToProblemDetailsMapper.MapToProblemDetails(
                similarResult,
                HttpContext);

            return new ObjectResult(problemDetails) { StatusCode = problemDetails.Status };
        }

        List<Guid> relatedIds = [.. similarResult.Value.Tracks
            .Where(t => t.Score > 0)
            .Select(t => t.TrackId)];
        if (relatedIds.Count == 0)
        {
            return Ok(Array.Empty<TrackSummary>());
        }

        Result<TrackList> tracksResult = await Mediator.Send(
            new ListTracksByIdsQuery(relatedIds),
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

    [EndpointSummary("Get the Lyrics of a Track")]
    [EndpointDescription(
        "Returns the lines of the Track's lyrics in the order they are sung, with start times " +
        "if they are synced, or 204 when the Track has no lyrics.")]
    [ProducesResponseType(typeof(TrackLyricsDetails), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    [AllowAnonymous]
    [HttpGet("{id:guid}/lyrics")]
    public async Task<ActionResult<TrackLyricsDetails>> GetLyrics(
        [FromRoute] Guid id,
        CancellationToken cancellationToken = default)
    {
        Result<TrackLyricsDetails> result = await Mediator.Send(
            new GetTrackLyricsQuery(id),
            cancellationToken);
        if (result.IsFailure && result.Errors.Contains(LyricsErrors.NotFound))
        {
            return NoContent();
        }

        if (result.IsFailure)
        {
            ProblemDetails problemDetails = ResultToProblemDetailsMapper.MapToProblemDetails(
                result,
                HttpContext);

            return new ObjectResult(problemDetails) { StatusCode = problemDetails.Status };
        }

        return Ok(result.Value);
    }

    [EndpointSummary("List the Lyrics of Tracks by IDs")]
    [EndpointDescription(
        "Returns the lyrics of the Tracks with these IDs (up to 100, as ?ids=…&ids=…) in any order. " +
        "Tracks without lyrics are left out. For keeping them on a device together with the songs.")]
    [ProducesResponseType(typeof(IEnumerable<TrackLyricsDetails>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    [AllowAnonymous]
    [HttpGet("batch/lyrics")]
    public async Task<ActionResult<IEnumerable<TrackLyricsDetails>>> ListLyricsByIds(
        [FromQuery] Guid[] ids,
        CancellationToken cancellationToken = default)
    {
        if (ids.Length > MaxBatchSize)
        {
            return Problem(
                statusCode: StatusCodes.Status400BadRequest,
                title: "Too many track IDs.",
                detail: $"Ask for at most {MaxBatchSize} tracks at a time.");
        }

        Result<IReadOnlyList<TrackLyricsDetails>> result = await Mediator.Send(
            new ListTrackLyricsQuery(ids),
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

    [EndpointSummary("Look up the Lyrics of a Track")]
    [EndpointDescription(
        "Asks a public lyrics database for the Track's lyrics and returns them without saving them, " +
        "or 204 when it has none.")]
    [ProducesResponseType(typeof(LyricsSuggestion), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status503ServiceUnavailable)]
    [Authorize(Roles = UserRoles.Creator)]
    [HttpGet("{id:guid}/lyrics/suggestion")]
    public async Task<ActionResult<LyricsSuggestion>> SuggestLyrics(
        [FromRoute] Guid id,
        CancellationToken cancellationToken = default)
    {
        Result<LyricsSuggestion> result = await Mediator.Send(
            new SuggestTrackLyricsQuery(id),
            cancellationToken);
        if (result.IsFailure && result.Errors.Contains(LyricsErrors.NotFound))
        {
            return NoContent();
        }

        if (result.IsFailure)
        {
            ProblemDetails problemDetails = ResultToProblemDetailsMapper.MapToProblemDetails(
                result,
                HttpContext);

            return new ObjectResult(problemDetails) { StatusCode = problemDetails.Status };
        }

        return Ok(result.Value);
    }

    [EndpointSummary("Update the Lyrics of a Track")]
    [EndpointDescription("Adds lyrics to the Track, or replaces the ones it has.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    [Authorize(Roles = UserRoles.Creator)]
    [HttpPut("{id:guid}/lyrics")]
    public async Task<ActionResult> UpdateLyrics(
        [FromRoute] Guid id,
        [FromBody] UpdateTrackLyricsRequest request,
        CancellationToken cancellationToken = default)
    {
        Result<UpdateTrackLyricsCommandResult> result = await Mediator.Send(
            new UpdateTrackLyricsCommand(
                id,
                request.Lines),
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

    [EndpointSummary("Delete the Lyrics of a Track")]
    [EndpointDescription("Removes the Track's lyrics. Succeeds when it has none too.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    [Authorize(Roles = UserRoles.Creator)]
    [HttpDelete("{id:guid}/lyrics")]
    public async Task<ActionResult> DeleteLyrics(
        [FromRoute] Guid id,
        CancellationToken cancellationToken = default)
    {
        Result<DeleteTrackLyricsCommandResult> result = await Mediator.Send(
            new DeleteTrackLyricsCommand(id),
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

    [EndpointSummary("Delete Track")]
    [EndpointDescription("Completely deletes a Track, " +
        "unlinks the Audio asset from it and removes it from all albums and playlists.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    [Authorize(Roles = UserRoles.Creator)]
    [HttpDelete("{id:guid}")]
    public async Task<ActionResult> Delete(
        [FromRoute] Guid id,
        CancellationToken cancellationToken = default)
    {
        Result<DeleteTrackCommandResult> result = await Mediator.Send(
            new DeleteTrackCommand(id),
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
