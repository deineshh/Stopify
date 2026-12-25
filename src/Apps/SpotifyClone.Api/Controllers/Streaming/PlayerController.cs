using System.Text.Json;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using SpotifyClone.Api.Contracts.v1.Streaming.Playback.AddTracksToQueue;
using SpotifyClone.Api.Contracts.v1.Streaming.Playback.AddTrackToQueue;
using SpotifyClone.Api.Contracts.v1.Streaming.Playback.ControlPlayback;
using SpotifyClone.Api.Contracts.v1.Streaming.Playback.GetQueue;
using SpotifyClone.Api.Contracts.v1.Streaming.Playback.ListRecentlyPlayed;
using SpotifyClone.Api.Contracts.v1.Streaming.Playback.ManipulatePlayback;
using SpotifyClone.Api.Contracts.v1.Streaming.Playback.RecordOfflinePlays;
using SpotifyClone.Api.Contracts.v1.Streaming.Playback.RemoveTrackFromQueue;
using SpotifyClone.Api.Contracts.v1.Streaming.Playback.ReportVolume;
using SpotifyClone.Api.Contracts.v1.Streaming.Playback.SkipToNext;
using SpotifyClone.Api.Contracts.v1.Streaming.Playback.SkipToTrack;
using SpotifyClone.Api.Contracts.v1.Streaming.Playback.StartPlayback;
using SpotifyClone.Api.Contracts.v1.Streaming.Playback.ToggleRepeatMode;
using SpotifyClone.Api.Contracts.v1.Streaming.Playback.ToggleShuffle;
using SpotifyClone.Api.Contracts.v1.Streaming.Playback.TransferPlayback;
using SpotifyClone.Api.Contracts.v1.Streaming.Playback.UpdatePosition;
using SpotifyClone.Api.Extensions;
using SpotifyClone.Api.Mappers;
using SpotifyClone.Catalog.Application.Features.Albums.Queries;
using SpotifyClone.Catalog.Application.Features.Albums.Queries.GetDetails;
using SpotifyClone.Catalog.Application.Features.Albums.Queries.List;
using SpotifyClone.Catalog.Application.Features.Artists.Queries;
using SpotifyClone.Catalog.Application.Features.Artists.Queries.List;
using SpotifyClone.Catalog.Application.Features.Tracks.Queries;
using SpotifyClone.Catalog.Application.Features.Tracks.Queries.GetSummary;
using SpotifyClone.Catalog.Application.Features.Tracks.Queries.ListByIds;
using SpotifyClone.Catalog.Domain.Aggregates.Tracks.Enums;
using SpotifyClone.Playlists.Application.Features.Playlists.Queries;
using SpotifyClone.Playlists.Application.Features.Playlists.Queries.GetDetails;
using SpotifyClone.Playlists.Application.Features.Playlists.Queries.List;
using SpotifyClone.Shared.BuildingBlocks.Application.Auth;
using SpotifyClone.Shared.BuildingBlocks.Application.Pagination;
using SpotifyClone.Shared.BuildingBlocks.Application.Results;
using SpotifyClone.Streaming.Application.Abstractions.Services.Models;
using SpotifyClone.Streaming.Application.Errors;
using SpotifyClone.Streaming.Application.Features.Mixes.Queries;
using SpotifyClone.Streaming.Application.Features.Mixes.Queries.GetDetails;
using SpotifyClone.Streaming.Application.Features.Playback.Commands.AddTracksToQueue;
using SpotifyClone.Streaming.Application.Features.Playback.Commands.AddTrackToQueue;
using SpotifyClone.Streaming.Application.Features.Playback.Commands.Control;
using SpotifyClone.Streaming.Application.Features.Playback.Commands.Pause;
using SpotifyClone.Streaming.Application.Features.Playback.Commands.RecordOfflinePlays;
using SpotifyClone.Streaming.Application.Features.Playback.Commands.RemoveTrackFromQueue;
using SpotifyClone.Streaming.Application.Features.Playback.Commands.ReportVolume;
using SpotifyClone.Streaming.Application.Features.Playback.Commands.Resume;
using SpotifyClone.Streaming.Application.Features.Playback.Commands.SeekPosition;
using SpotifyClone.Streaming.Application.Features.Playback.Commands.SkipToNext;
using SpotifyClone.Streaming.Application.Features.Playback.Commands.SkipToPrevious;
using SpotifyClone.Streaming.Application.Features.Playback.Commands.Start;
using SpotifyClone.Streaming.Application.Features.Playback.Commands.SyncPosition;
using SpotifyClone.Streaming.Application.Features.Playback.Commands.ToggleRepeatMode;
using SpotifyClone.Streaming.Application.Features.Playback.Commands.ToggleShuffle;
using SpotifyClone.Streaming.Application.Features.Playback.Commands.Transfer;
using SpotifyClone.Streaming.Application.Features.Playback.Queries;
using SpotifyClone.Streaming.Application.Features.Playback.Queries.GetDetails;
using SpotifyClone.Streaming.Application.Features.Playback.Queries.GetQueue;
using SpotifyClone.Streaming.Application.Features.Playback.Queries.ListDevices;
using SpotifyClone.Streaming.Application.Features.Playback.Queries.ListRecentlyPlayed;
using SpotifyClone.Streaming.Application.Features.Radio.Queries;
using SpotifyClone.Streaming.Application.Features.Radio.Queries.GetTrackRadio;
using SpotifyClone.Streaming.Domain.Aggregates.PlaybackSessions.Enums;
using SpotifyClone.Streaming.Domain.ValueObjects;

namespace SpotifyClone.Api.Controllers.Streaming;

[Route("api/v1/me/playback")]
public sealed class PlaybackController(IMediator mediator)
    : ApiController(mediator)
{
    /// <summary>Playing an artist, a genre or a mood queues up to this many of its songs, the most played first.</summary>
    private const int MaxTopTracks = 100;

    [EndpointSummary("Start Playback")]
    [EndpointDescription("With the current User, modifies an existing Playback session or create a new one. An Artist, a Genre and a Mood play their most played Tracks, a Radio plays Tracks similar to one, a Mix is one of those made for the User.")]
    [ProducesResponseType(typeof(StartPlaybackResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    [Authorize(Roles = UserRoles.Listener)]
    [HttpPost("play")]
    public async Task<ActionResult<StartPlaybackResponse>> Start(
        [FromBody] StartPlaybackRequest request,
        CancellationToken cancellationToken = default)
    {
        if (!PlaybackContext.IsValid(request.ContextType, request.ContextExternalId))
        {
            ProblemDetails problemDetails = ResultToProblemDetailsMapper.MapToProblemDetails(
                Result.Failure<StartPlaybackResponse>(PlaybackErrors.InvalidContext),
                HttpContext);
            return new ObjectResult(problemDetails) { StatusCode = problemDetails.Status };
        }

        var context = PlaybackContext.From(request.ContextType, request.ContextExternalId);
        if (context.Type == PlaybackContext.SearchType && request.StartTrackId is null)
        {
            // A search has no list of its own: it plays the song that was picked (and the results sent with it).
            ProblemDetails problemDetails = ResultToProblemDetailsMapper.MapToProblemDetails(
                Result.Failure<StartPlaybackResponse>(PlaybackErrors.InvalidContext),
                HttpContext);
            return new ObjectResult(problemDetails) { StatusCode = problemDetails.Status };
        }

        if (request.StartTrackId is not null)
        {
            Result<TrackSummary> startTrackResult = await Mediator.Send(
                new GetTrackSummaryQuery(request.StartTrackId.Value), cancellationToken);
            if (startTrackResult.IsFailure)
            {
                ProblemDetails problemDetails = ResultToProblemDetailsMapper.MapToProblemDetails(
                    startTrackResult, HttpContext);
                return new ObjectResult(problemDetails) { StatusCode = problemDetails.Status };
            }
        }

        Result<IEnumerable<Guid>> tracksResult = await GetTracksByContextAsync(
            context, request.StartTrackId, request.TrackIds, cancellationToken);
        if (tracksResult.IsFailure)
        {
            ProblemDetails problemDetails = ResultToProblemDetailsMapper.MapToProblemDetails(
                tracksResult, HttpContext);
            return new ObjectResult(problemDetails) { StatusCode = problemDetails.Status };
        }

        Result<StartPlaybackCommandResult> playbackResult = await Mediator.Send(
            new StartPlaybackCommand(
                request.DeviceId,
                context.Type,
                context.ExternalId,
                request.StartTrackId,
                tracksResult.Value),
            cancellationToken);
        if (playbackResult.IsFailure)
        {
            ProblemDetails problemDetails = ResultToProblemDetailsMapper.MapToProblemDetails(
                playbackResult, HttpContext);

            return new ObjectResult(problemDetails) { StatusCode = problemDetails.Status };
        }

        return Ok(new StartPlaybackResponse(
            playbackResult.Value.HlsUrl,
            playbackResult.Value.DashUrl,
            playbackResult.Value.StartPositionMs,
            playbackResult.Value.TrackId));
    }

    [EndpointSummary("Get Playback Session details")]
    [EndpointDescription("Get current User' Playback Session details. 204 when the User has never played anything.")]
    [ProducesResponseType(typeof(PlaybackSessionDetails), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    [Authorize(Roles = UserRoles.Listener)]
    [HttpGet]
    public async Task<ActionResult<PlaybackSessionDetails>> GetDetails(
        CancellationToken cancellationToken = default)
    {
        Result<PlaybackSessionDetails> result = await Mediator.Send(
            new GetPlaybackSessionDetailsQuery(),
            cancellationToken);
        if (result.IsFailure && result.Errors.Contains(PlaybackErrors.SessionNotFound))
        {
            return NoContent();
        }

        if (result.IsFailure)
        {
            ProblemDetails problemDetails = ResultToProblemDetailsMapper.MapToProblemDetails(
                result, HttpContext);

            return new ObjectResult(problemDetails) { StatusCode = problemDetails.Status };
        }

        return Ok(result.Value);
    }

    [EndpointSummary("Record offline Plays")]
    [EndpointDescription("Adds what a device of the current User played without a connection to the Playback history. A Play that's sent again (same ID) counts once.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    [Authorize(Roles = UserRoles.Listener)]
    [HttpPost("history")]
    public async Task<ActionResult> RecordOfflinePlays(
        [FromBody] RecordOfflinePlaysRequest request,
        CancellationToken cancellationToken = default)
    {
        Result<RecordOfflinePlaysCommandResult> result = await Mediator.Send(
            new RecordOfflinePlaysCommand([.. request.Plays.Select(p => new OfflinePlay(
                p.Id, p.TrackId, p.ContextType, p.ContextExternalId, p.PlayedAtUtc))]),
            cancellationToken);
        if (result.IsFailure)
        {
            ProblemDetails problemDetails = ResultToProblemDetailsMapper.MapToProblemDetails(
                result, HttpContext);

            return new ObjectResult(problemDetails) { StatusCode = problemDetails.Status };
        }

        return NoContent();
    }

    [EndpointSummary("List Recently Played")]
    [EndpointDescription("Returns the Albums, Playlists and Artists the current User played from, each once, the last played first, with pagination support. Ones the User can't see (unpublished, private, deleted) are left out of the page but still count in X-Pagination.")]
    [ProducesResponseType(typeof(IEnumerable<RecentlyPlayedResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    [Authorize(Roles = UserRoles.Listener)]
    [HttpGet("history")]
    public async Task<ActionResult<IEnumerable<RecentlyPlayedResponse>>> ListRecentlyPlayed(
        [FromQuery] PaginationParams pagination,
        CancellationToken cancellationToken = default)
    {
        Result<RecentlyPlayedContextList> contextsResult = await Mediator.Send(
            new ListRecentlyPlayedQuery(pagination),
            cancellationToken);
        if (contextsResult.IsFailure)
        {
            ProblemDetails problemDetails = ResultToProblemDetailsMapper.MapToProblemDetails(
                contextsResult, HttpContext);
            return new ObjectResult(problemDetails) { StatusCode = problemDetails.Status };
        }

        PagedList<RecentlyPlayedContextSummary> contexts = contextsResult.Value.Contexts;

        Result<Dictionary<Guid, AlbumSummary>> albumsResult = await GetAlbumsByIdAsync(
            GetExternalIds(contexts.Items, PlaybackContext.AlbumType), cancellationToken);
        if (albumsResult.IsFailure)
        {
            ProblemDetails problemDetails = ResultToProblemDetailsMapper.MapToProblemDetails(
                albumsResult, HttpContext);
            return new ObjectResult(problemDetails) { StatusCode = problemDetails.Status };
        }

        Result<Dictionary<Guid, PlaylistSummary>> playlistsResult = await GetPlaylistsByIdAsync(
            GetExternalIds(contexts.Items, PlaybackContext.PlaylistType), cancellationToken);
        if (playlistsResult.IsFailure)
        {
            ProblemDetails problemDetails = ResultToProblemDetailsMapper.MapToProblemDetails(
                playlistsResult, HttpContext);
            return new ObjectResult(problemDetails) { StatusCode = problemDetails.Status };
        }

        Result<Dictionary<Guid, ArtistSummary>> artistsResult = await GetArtistsByIdAsync(
            GetExternalIds(contexts.Items, PlaybackContext.ArtistType), cancellationToken);
        if (artistsResult.IsFailure)
        {
            ProblemDetails problemDetails = ResultToProblemDetailsMapper.MapToProblemDetails(
                artistsResult, HttpContext);
            return new ObjectResult(problemDetails) { StatusCode = problemDetails.Status };
        }

        Response.Headers.Append("X-Pagination", JsonSerializer.Serialize(new
        {
            page = contexts.Page,
            pageSize = contexts.PageSize,
            hasPreviousPage = contexts.HasPreviousPage,
            hasNextPage = contexts.HasNextPage,
            totalCount = contexts.TotalCount,
        }));

        return Ok(contexts.Items
            .Select(c => new RecentlyPlayedResponse(
                c.ContextType,
                c.PlayedAtUtc,
                albumsResult.Value.GetValueOrDefault(c.ContextExternalId),
                playlistsResult.Value.GetValueOrDefault(c.ContextExternalId),
                artistsResult.Value.GetValueOrDefault(c.ContextExternalId)))
            .Where(r => r.Album is not null || r.Playlist is not null || r.Artist is not null)
            .ToList());
    }

    [EndpointSummary("Get Playback Queue")]
    [EndpointDescription("Get current User's Playback Queue.")]
    [ProducesResponseType(typeof(GetPlaybackQueueResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    [Authorize(Roles = UserRoles.Listener)]
    [HttpGet("queue")]
    public async Task<ActionResult<GetPlaybackQueueResponse>> GetQueue(
        CancellationToken cancellationToken = default)
    {
        Result<PlaybackQueueDetails> queueResult = await Mediator.Send(
            new GetPlaybackQueueQuery(),
            cancellationToken);
        if (queueResult.IsFailure)
        {
            ProblemDetails problemDetails = ResultToProblemDetailsMapper.MapToProblemDetails(
                queueResult, HttpContext);
            return new ObjectResult(problemDetails) { StatusCode = problemDetails.Status };
        }

        Result<TrackSummary>? currentTrackResult = null;
        if (queueResult.Value.CurrentTrackId is not null)
        {
            currentTrackResult = await Mediator.Send(
            new GetTrackSummaryQuery(queueResult.Value.CurrentTrackId.Value),
            cancellationToken);
            if (currentTrackResult.IsFailure)
            {
                ProblemDetails problemDetails = ResultToProblemDetailsMapper.MapToProblemDetails(
                    currentTrackResult, HttpContext);
                return new ObjectResult(problemDetails) { StatusCode = problemDetails.Status };
            }
        }

        TrackList tracksInQueue = new(new PagedList<TrackSummary>());
        if (queueResult.Value.TracksInQueue.Any())
        {
            Result<TrackList> tracksInQueueResult = await Mediator.Send(
            new ListTracksByIdsQuery(queueResult.Value.TracksInQueue),
            cancellationToken);
            if (tracksInQueueResult.IsFailure)
            {
                ProblemDetails problemDetails = ResultToProblemDetailsMapper.MapToProblemDetails(
                    tracksInQueueResult, HttpContext);
                return new ObjectResult(problemDetails) { StatusCode = problemDetails.Status };
            }
            tracksInQueue = tracksInQueueResult.Value;
        }

        Response.Headers.Append("X-Pagination", JsonSerializer.Serialize(new
        {
            page = tracksInQueue.Tracks.Page,
            pageSize = tracksInQueue.Tracks.PageSize,
            hasPreviousPage = tracksInQueue.Tracks.HasPreviousPage,
            hasNextPage = tracksInQueue.Tracks.HasNextPage,
            totalCount = tracksInQueue.Tracks.TotalCount,
        }));

        return Ok(new GetPlaybackQueueResponse(
            currentTrackResult?.Value,
            tracksInQueue.Tracks.Items));
    }

    [EndpointSummary("Add Track to Playback Queue")]
    [EndpointDescription("Adds a Track to the current User's Playback Queue.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    [Authorize(Roles = UserRoles.Listener)]
    [HttpPost("queue")]
    public async Task<ActionResult> AddTrackToQueue(
        [FromBody] AddTrackToPlaybackQueueRequest request,
        CancellationToken cancellationToken = default)
    {
        Result<TrackSummary> trackResult = await Mediator.Send(
            new GetTrackSummaryQuery(request.TrackId),
            cancellationToken);
        if (trackResult.IsFailure)
        {
            ProblemDetails problemDetails = ResultToProblemDetailsMapper.MapToProblemDetails(
                trackResult, HttpContext);

            return new ObjectResult(problemDetails) { StatusCode = problemDetails.Status };
        }

        Result<AddTrackToPlaybackQueueCommandResult> addTrackToQueueResult = await Mediator.Send(
            new AddTrackToPlaybackQueueCommand(request.TrackId),
            cancellationToken);
        if (addTrackToQueueResult.IsFailure)
        {
            ProblemDetails problemDetails = ResultToProblemDetailsMapper.MapToProblemDetails(
                addTrackToQueueResult, HttpContext);

            return new ObjectResult(problemDetails) { StatusCode = problemDetails.Status };
        }

        return NoContent();
    }

    [EndpointSummary("Add several Tracks to Playback Queue")]
    [EndpointDescription("Adds the Tracks of an Album or a Playlist to the current User's Playback Queue, in order. Unpublished ones are left out.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    [Authorize(Roles = UserRoles.Listener)]
    [HttpPost("queue/batch")]
    public async Task<ActionResult> AddTracksToQueue(
        [FromBody] AddTracksToPlaybackQueueRequest request,
        CancellationToken cancellationToken = default)
    {
        Result<IReadOnlyList<TrackSummary>> tracksResult = await Mediator.GetPublishedTracksAsync(
            request.TrackIds, cancellationToken);
        if (tracksResult.IsFailure)
        {
            ProblemDetails problemDetails = ResultToProblemDetailsMapper.MapToProblemDetails(
                tracksResult, HttpContext);

            return new ObjectResult(problemDetails) { StatusCode = problemDetails.Status };
        }

        Result<AddTracksToPlaybackQueueCommandResult> result = await Mediator.Send(
            new AddTracksToPlaybackQueueCommand([.. tracksResult.Value.Select(t => t.Id)]),
            cancellationToken);
        if (result.IsFailure)
        {
            ProblemDetails problemDetails = ResultToProblemDetailsMapper.MapToProblemDetails(
                result, HttpContext);

            return new ObjectResult(problemDetails) { StatusCode = problemDetails.Status };
        }

        return NoContent();
    }

    [EndpointSummary("Remove Track from Playback Queue")]
    [EndpointDescription("Removes a Track from the current User's Playback Queue.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    [Authorize(Roles = UserRoles.Listener)]
    [HttpDelete("queue/{trackId:guid}")]
    public async Task<ActionResult> RemoveTrackFromQueue(
        [FromRoute] RemoveTrackFromPlaybackQueueRequest request,
        CancellationToken cancellationToken = default)
    {
        Result<TrackSummary> trackResult = await Mediator.Send(
            new GetTrackSummaryQuery(request.TrackId),
            cancellationToken);
        if (trackResult.IsFailure)
        {
            ProblemDetails problemDetails = ResultToProblemDetailsMapper.MapToProblemDetails(
                trackResult, HttpContext);

            return new ObjectResult(problemDetails) { StatusCode = problemDetails.Status };
        }

        Result<RemoveTrackFromPlaybackQueueCommandResult> removeTrackFromQueueResult = await Mediator.Send(
            new RemoveTrackFromPlaybackQueueCommand(request.TrackId),
            cancellationToken);
        if (removeTrackFromQueueResult.IsFailure)
        {
            ProblemDetails problemDetails = ResultToProblemDetailsMapper.MapToProblemDetails(
                removeTrackFromQueueResult, HttpContext);

            return new ObjectResult(problemDetails) { StatusCode = problemDetails.Status };
        }

        return NoContent();
    }

    [EndpointSummary("List Devices")]
    [EndpointDescription("Returns the current User's devices that are online (connected to the streaming hub), so the playback can be moved to them.")]
    [ProducesResponseType(typeof(IEnumerable<DeviceSummary>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    [Authorize(Roles = UserRoles.Listener)]
    [HttpGet("devices")]
    public async Task<ActionResult<IEnumerable<DeviceSummary>>> ListDevices(
        CancellationToken cancellationToken = default)
    {
        Result<DeviceList> result = await Mediator.Send(
            new ListDevicesQuery(),
            cancellationToken);
        if (result.IsFailure)
        {
            ProblemDetails problemDetails = ResultToProblemDetailsMapper.MapToProblemDetails(
                result, HttpContext);

            return new ObjectResult(problemDetails) { StatusCode = problemDetails.Status };
        }

        return Ok(result.Value.Devices);
    }

    [EndpointSummary("Transfer Playback")]
    [EndpointDescription("Goes on playing on another device of the current User (or on the one asking), from the same position and with the same queue. The other device is told to start, the one that was playing to stop.")]
    [ProducesResponseType(typeof(TransferPlaybackResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    [Authorize(Roles = UserRoles.Listener)]
    [HttpPut("device")]
    public async Task<ActionResult<TransferPlaybackResponse>> Transfer(
        [FromBody] TransferPlaybackRequest request,
        CancellationToken cancellationToken = default)
    {
        Result<TransferPlaybackCommandResult> result = await Mediator.Send(
            new TransferPlaybackCommand(request.DeviceId, request.TargetDeviceId),
            cancellationToken);
        if (result.IsFailure)
        {
            ProblemDetails problemDetails = ResultToProblemDetailsMapper.MapToProblemDetails(
                result, HttpContext);

            return new ObjectResult(problemDetails) { StatusCode = problemDetails.Status };
        }

        return Ok(new TransferPlaybackResponse(
            result.Value.HlsUrl,
            result.Value.DashUrl,
            result.Value.StartPositionMs,
            result.Value.TrackId));
    }

    [EndpointSummary("Control Playback on another device")]
    [EndpointDescription("Remote control: tells the current User's device that has the Playback Session what to do. It changes the session itself, and the other devices get to know through the streaming hub.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    [Authorize(Roles = UserRoles.Listener)]
    [HttpPost("control")]
    public async Task<ActionResult> Control(
        [FromBody] ControlPlaybackRequest request,
        CancellationToken cancellationToken = default)
    {
        Result<ControlPlaybackCommandResult> result = await Mediator.Send(
            new ControlPlaybackCommand(
                request.DeviceId,
                new PlaybackControl(request.Action, request.Value, request.TrackId, request.Target)),
            cancellationToken);
        if (result.IsFailure)
        {
            ProblemDetails problemDetails = ResultToProblemDetailsMapper.MapToProblemDetails(
                result, HttpContext);

            return new ObjectResult(problemDetails) { StatusCode = problemDetails.Status };
        }

        return NoContent();
    }

    [EndpointSummary("Report Volume")]
    [EndpointDescription("A device of the current User says how loud it is, so the others can show and change it. Ignored when it isn't online.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    [Authorize(Roles = UserRoles.Listener)]
    [HttpPut("volume")]
    public async Task<ActionResult> ReportVolume(
        [FromBody] ReportDeviceVolumeRequest request,
        CancellationToken cancellationToken = default)
    {
        Result<ReportDeviceVolumeCommandResult> result = await Mediator.Send(
            new ReportDeviceVolumeCommand(request.DeviceId, request.Volume),
            cancellationToken);
        if (result.IsFailure)
        {
            ProblemDetails problemDetails = ResultToProblemDetailsMapper.MapToProblemDetails(
                result, HttpContext);

            return new ObjectResult(problemDetails) { StatusCode = problemDetails.Status };
        }

        return NoContent();
    }

    [EndpointSummary("Resume Playback")]
    [EndpointDescription("With the current User, resumes the playback and updates the Playback session.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    [Authorize(Roles = UserRoles.Listener)]
    [HttpPost("resume")]
    public async Task<ActionResult> Resume(
        [FromBody] ManipulatePlaybackRequest request,
        CancellationToken cancellationToken = default)
    {
        Result<ResumePlaybackCommandResult> result = await Mediator.Send(
            new ResumePlaybackCommand(request.DeviceId),
            cancellationToken);
        if (result.IsFailure)
        {
            ProblemDetails problemDetails = ResultToProblemDetailsMapper.MapToProblemDetails(
                result, HttpContext);

            return new ObjectResult(problemDetails) { StatusCode = problemDetails.Status };
        }

        return NoContent();
    }

    [EndpointSummary("Pause Playback")]
    [EndpointDescription("With the current User, pauses the playback and updates the Playback session.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    [Authorize(Roles = UserRoles.Listener)]
    [HttpPost("pause")]
    public async Task<ActionResult> Pause(
        [FromBody] ManipulatePlaybackRequest request,
        CancellationToken cancellationToken = default)
    {
        Result<PausePlaybackCommandResult> result = await Mediator.Send(
            new PausePlaybackCommand(request.DeviceId),
            cancellationToken);
        if (result.IsFailure)
        {
            ProblemDetails problemDetails = ResultToProblemDetailsMapper.MapToProblemDetails(
                result, HttpContext);

            return new ObjectResult(problemDetails) { StatusCode = problemDetails.Status };
        }

        return NoContent();
    }

    [EndpointSummary("Sync Playback position")]
    [EndpointDescription("Syncronize current User Playback Session's position (in milliseconds).")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    [Authorize(Roles = UserRoles.Listener)]
    [HttpPatch("sync")]
    public async Task<ActionResult> SyncPosition(
        [FromBody] UpdatePlaybackPositionRequest request,
        CancellationToken cancellationToken = default)
    {
        Result<SyncPlaybackPositionCommandResult> result = await Mediator.Send(
            new SyncPlaybackPositionCommand(
                request.DeviceId,
                request.PositionMs),
            cancellationToken);
        if (result.IsFailure)
        {
            ProblemDetails problemDetails = ResultToProblemDetailsMapper.MapToProblemDetails(
                result, HttpContext);

            return new ObjectResult(problemDetails) { StatusCode = problemDetails.Status };
        }

        return NoContent();
    }

    [EndpointSummary("Seek Playback position")]
    [EndpointDescription("Seek current User Playback Session's position (in milliseconds).")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    [Authorize(Roles = UserRoles.Listener)]
    [HttpPatch("seek")]
    public async Task<ActionResult> SeekPosition(
        [FromBody] UpdatePlaybackPositionRequest request,
        CancellationToken cancellationToken = default)
    {
        Result<SeekPlaybackPositionCommandResult> result = await Mediator.Send(
            new SeekPlaybackPositionCommand(
                request.DeviceId,
                request.PositionMs),
            cancellationToken);
        if (result.IsFailure)
        {
            ProblemDetails problemDetails = ResultToProblemDetailsMapper.MapToProblemDetails(
                result, HttpContext);

            return new ObjectResult(problemDetails) { StatusCode = problemDetails.Status };
        }

        return NoContent();
    }

    [EndpointSummary("Skip to next Track")]
    [EndpointDescription("Skips the Playback to the next Track in the Queue, or jumps ahead to the given one.")]
    [ProducesResponseType(typeof(SkipToTrackResponse), StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    [Authorize(Roles = UserRoles.Listener)]
    [HttpPost("next")]
    public async Task<ActionResult> SkipToNext(
        [FromBody] SkipToNextTrackRequest request,
        CancellationToken cancellationToken = default)
    {
        Result<SkipToNextTrackCommandResult> skipToNextResult;
        var triedTrackIds = new HashSet<Guid>();

        while (true)
        {
            // Only the first skip jumps ahead. If that song can't be played, the one after it is.
            skipToNextResult = await Mediator.Send(
                new SkipToNextTrackCommand(request.DeviceId, triedTrackIds.Count == 0 ? request.TrackId : null),
                cancellationToken);
            if (skipToNextResult.IsFailure)
            {
                ProblemDetails problemDetails = ResultToProblemDetailsMapper.MapToProblemDetails(
                    skipToNextResult, HttpContext);

                return new ObjectResult(problemDetails) { StatusCode = problemDetails.Status };
            }

            // Nothing to play next: the session stopped on the last song.
            if (skipToNextResult.Value.TrackId is null)
            {
                break;
            }

            // Back at a song already tried (repeat is on and nothing is playable): stop.
            if (!triedTrackIds.Add(skipToNextResult.Value.TrackId.Value))
            {
                return await StopAsync(request.DeviceId, cancellationToken);
            }

            // Playable - done; a draft or a deleted song - skip it too.
            if (await IsPlayableAsync(skipToNextResult.Value.TrackId.Value, cancellationToken))
            {
                break;
            }
        }

        return Ok(new SkipToTrackResponse(
            skipToNextResult.Value.HlsUrl,
            skipToNextResult.Value.DashUrl,
            skipToNextResult.Value.StartPositionMs,
            skipToNextResult.Value.TrackId));
    }

    [EndpointSummary("Skip to previous Track")]
    [EndpointDescription("Skips the Playback to the previous Track from the history.")]
    [ProducesResponseType(typeof(SkipToTrackResponse), StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    [Authorize(Roles = UserRoles.Listener)]
    [HttpPost("previous")]
    public async Task<ActionResult> SkipToPrevious(
        [FromBody] ManipulatePlaybackRequest request,
        CancellationToken cancellationToken = default)
    {
        Result<SkipToPreviousTrackCommandResult> skipToPreviousResult;
        var triedTrackIds = new HashSet<Guid>();

        while (true)
        {
            skipToPreviousResult = await Mediator.Send(
                new SkipToPreviousTrackCommand(request.DeviceId),
                cancellationToken);
            if (skipToPreviousResult.IsFailure)
            {
                ProblemDetails problemDetails = ResultToProblemDetailsMapper.MapToProblemDetails(
                    skipToPreviousResult, HttpContext);

                return new ObjectResult(problemDetails) { StatusCode = problemDetails.Status };
            }

            // No history: the current song starts over.
            if (skipToPreviousResult.Value.TrackId is null)
            {
                break;
            }

            if (!triedTrackIds.Add(skipToPreviousResult.Value.TrackId.Value))
            {
                return await StopAsync(request.DeviceId, cancellationToken);
            }

            // Playable - done; a draft or a deleted song - go back one more.
            if (await IsPlayableAsync(skipToPreviousResult.Value.TrackId.Value, cancellationToken))
            {
                break;
            }
        }

        return Ok(new SkipToTrackResponse(
            skipToPreviousResult.Value.HlsUrl,
            skipToPreviousResult.Value.DashUrl,
            skipToPreviousResult.Value.StartPositionMs,
            skipToPreviousResult.Value.TrackId));
    }

    [EndpointSummary("Toggle Playback Shuffle")]
    [EndpointDescription("Toggles the Shuffle mode on current User's Playback.")]
    [ProducesResponseType(typeof(TogglePlaybackShuffleResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    [Authorize(Roles = UserRoles.Listener)]
    [HttpPatch("shuffle")]
    public async Task<ActionResult<TogglePlaybackShuffleResponse>> ToggleShuffle(
        [FromBody] ManipulatePlaybackRequest request,
        CancellationToken cancellationToken = default)
    {
        Result<TogglePlaybackShuffleCommandResult> result = await Mediator.Send(
            new TogglePlaybackShuffleCommand(request.DeviceId),
            cancellationToken);
        if (result.IsFailure)
        {
            ProblemDetails problemDetails = ResultToProblemDetailsMapper.MapToProblemDetails(
                result, HttpContext);

            return new ObjectResult(problemDetails) { StatusCode = problemDetails.Status };
        }

        return Ok(new TogglePlaybackShuffleResponse(
            result.Value.IsShuffled));
    }

    [EndpointSummary("Toggle Playback Repeat mode")]
    [EndpointDescription("Toggles the Repeat mode on current User's Playback.")]
    [ProducesResponseType(typeof(TogglePlaybackRepeatModeResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    [Authorize(Roles = UserRoles.Listener)]
    [HttpPatch("repeat")]
    public async Task<ActionResult<TogglePlaybackRepeatModeResponse>> ToggleRepeatMode(
        [FromBody] ManipulatePlaybackRequest request,
        CancellationToken cancellationToken = default)
    {
        Result<TogglePlaybackRepeatModeCommandResult> result = await Mediator.Send(
            new TogglePlaybackRepeatModeCommand(request.DeviceId),
            cancellationToken);
        if (result.IsFailure)
        {
            ProblemDetails problemDetails = ResultToProblemDetailsMapper.MapToProblemDetails(
                result, HttpContext);

            return new ObjectResult(problemDetails) { StatusCode = problemDetails.Status };
        }

        return Ok(new TogglePlaybackRepeatModeResponse(
            ((PlaybackRepeatMode)result.Value.RepeatMode).ToString()));
    }

    private async Task<bool> IsPlayableAsync(Guid trackId, CancellationToken cancellationToken)
    {
        Result<TrackSummary> trackResult = await Mediator.Send(
            new GetTrackSummaryQuery(trackId),
            cancellationToken);

        return trackResult.IsSuccess && trackResult.Value.Status != TrackStatus.Draft.Value;
    }

    /// <summary>Nothing in the queue can be played: pause the session and tell the player there's no track.</summary>
    private async Task<ActionResult> StopAsync(Guid deviceId, CancellationToken cancellationToken)
    {
        Result<PausePlaybackCommandResult> pauseResult = await Mediator.Send(
            new PausePlaybackCommand(deviceId),
            cancellationToken);
        if (pauseResult.IsFailure)
        {
            ProblemDetails problemDetails = ResultToProblemDetailsMapper.MapToProblemDetails(
                pauseResult, HttpContext);

            return new ObjectResult(problemDetails) { StatusCode = problemDetails.Status };
        }

        return Ok(new SkipToTrackResponse(null, null, null, null));
    }

    private static List<Guid> GetExternalIds(
        IEnumerable<RecentlyPlayedContextSummary> contexts,
        string contextType)
        => [.. contexts.Where(c => c.ContextType == contextType).Select(c => c.ContextExternalId)];

    private async Task<Result<Dictionary<Guid, AlbumSummary>>> GetAlbumsByIdAsync(
        List<Guid> albumIds,
        CancellationToken cancellationToken = default)
    {
        if (albumIds.Count == 0)
        {
            return new Dictionary<Guid, AlbumSummary>();
        }

        Result<AlbumList> albumsResult = await Mediator.Send(
            new ListAlbumsQuery(
                new AlbumFilterParams(Ids: albumIds),
                new PaginationParams { PageSize = albumIds.Count }),
            cancellationToken);
        if (albumsResult.IsFailure)
        {
            return Result.Failure<Dictionary<Guid, AlbumSummary>>(albumsResult.Errors);
        }

        return albumsResult.Value.Albums.Items.ToDictionary(a => a.Id);
    }

    private async Task<Result<Dictionary<Guid, PlaylistSummary>>> GetPlaylistsByIdAsync(
        List<Guid> playlistIds,
        CancellationToken cancellationToken = default)
    {
        if (playlistIds.Count == 0)
        {
            return new Dictionary<Guid, PlaylistSummary>();
        }

        Result<PlaylistList> playlistsResult = await Mediator.Send(
            new ListPlaylistsQuery(
                new PlaylistFilterParams(Ids: playlistIds),
                new PaginationParams { PageSize = playlistIds.Count }),
            cancellationToken);
        if (playlistsResult.IsFailure)
        {
            return Result.Failure<Dictionary<Guid, PlaylistSummary>>(playlistsResult.Errors);
        }

        return playlistsResult.Value.Playlists.Items.ToDictionary(p => p.Id);
    }

    private async Task<Result<Dictionary<Guid, ArtistSummary>>> GetArtistsByIdAsync(
        List<Guid> artistIds,
        CancellationToken cancellationToken = default)
    {
        if (artistIds.Count == 0)
        {
            return new Dictionary<Guid, ArtistSummary>();
        }

        Result<ArtistList> artistsResult = await Mediator.Send(
            new ListArtistsQuery(
                new ArtistFilterParams(Ids: artistIds),
                new PaginationParams { PageSize = artistIds.Count }),
            cancellationToken);
        if (artistsResult.IsFailure)
        {
            return Result.Failure<Dictionary<Guid, ArtistSummary>>(artistsResult.Errors);
        }

        return artistsResult.Value.Artists.Items.ToDictionary(a => a.Id);
    }

    private async Task<Result<IEnumerable<Guid>>> GetTracksByContextAsync(
        PlaybackContext context,
        Guid? startTrackId,
        IReadOnlyList<Guid>? trackIds,
        CancellationToken cancellationToken = default)
        => context.Type switch
        {
            PlaybackContext.AlbumType => await GetTracksByAlbumContextTypeAsync(
                context.ExternalId!.Value, cancellationToken),
            PlaybackContext.PlaylistType => await GetTracksByPlaylistContextTypeAsync(
                context.ExternalId!.Value, trackIds, cancellationToken),
            PlaybackContext.ArtistType => await GetTracksByArtistContextTypeAsync(
                context.ExternalId!.Value, cancellationToken),
            PlaybackContext.GenreType => await GetTracksByGenreContextTypeAsync(
                context.ExternalId!.Value, cancellationToken),
            PlaybackContext.MoodType => await GetTracksByMoodContextTypeAsync(
                context.ExternalId!.Value, cancellationToken),
            PlaybackContext.RadioType => await GetTracksByRadioContextTypeAsync(
                context.ExternalId!.Value, startTrackId, cancellationToken),
            PlaybackContext.MixType => await GetTracksByMixContextTypeAsync(
                context.ExternalId!.Value, cancellationToken),
            PlaybackContext.SearchType => await GetTracksBySearchContextTypeAsync(
                startTrackId!.Value, trackIds, cancellationToken),
            _ => Result.Failure<IEnumerable<Guid>>(PlaybackErrors.InvalidContext),
        };

    private async Task<Result<IEnumerable<Guid>>> GetTracksByAlbumContextTypeAsync(
        Guid contextExternalId,
        CancellationToken cancellationToken = default)
    {
        Result<AlbumDetails> albumResult = await Mediator.Send(
            new GetAlbumDetailsQuery(contextExternalId),
            cancellationToken);
        if (albumResult.IsFailure)
        {
            return Result.Failure<IEnumerable<Guid>>(albumResult.Errors);
        }

        return albumResult.Value.Tracks
            .Where(t => t.Status != TrackStatus.Draft.Value)
            .Select(t => t.Id).ToList();
    }

    private async Task<Result<IEnumerable<Guid>>> GetTracksByPlaylistContextTypeAsync(
        Guid contextExternalId,
        IReadOnlyList<Guid>? order,
        CancellationToken cancellationToken = default)
    {
        Result<PlaylistDetails> playlistResult = await Mediator.Send(
            new GetPlaylistDetailsQuery(contextExternalId),
            cancellationToken);
        if (playlistResult.IsFailure)
        {
            return Result.Failure<IEnumerable<Guid>>(playlistResult.Errors);
        }

        List<Guid> trackIds = [.. playlistResult.Value.Tracks.Select(t => t.Id)];

        // Only tracks of the playlist, and the ones the order doesn't know about at the end.
        return order is null
            ? trackIds
            : order.Intersect(trackIds).Union(trackIds).ToList();
    }

    private async Task<Result<IEnumerable<Guid>>> GetTracksByArtistContextTypeAsync(
        Guid contextExternalId,
        CancellationToken cancellationToken = default)
    {
        Result<IReadOnlyList<Guid>> tracksResult = await Mediator.GetArtistTopTrackIdsAsync(
            contextExternalId, MaxTopTracks, cancellationToken);
        if (tracksResult.IsFailure)
        {
            return Result.Failure<IEnumerable<Guid>>(tracksResult.Errors);
        }

        return tracksResult.Value.ToList();
    }

    private async Task<Result<IEnumerable<Guid>>> GetTracksByGenreContextTypeAsync(
        Guid contextExternalId,
        CancellationToken cancellationToken = default)
    {
        Result<IReadOnlyList<Guid>> tracksResult = await Mediator.GetGenreTopTrackIdsAsync(
            contextExternalId, MaxTopTracks, cancellationToken);
        if (tracksResult.IsFailure)
        {
            return Result.Failure<IEnumerable<Guid>>(tracksResult.Errors);
        }

        return tracksResult.Value.ToList();
    }

    private async Task<Result<IEnumerable<Guid>>> GetTracksByMoodContextTypeAsync(
        Guid contextExternalId,
        CancellationToken cancellationToken = default)
    {
        Result<IReadOnlyList<Guid>> tracksResult = await Mediator.GetMoodTopTrackIdsAsync(
            contextExternalId, MaxTopTracks, cancellationToken);
        if (tracksResult.IsFailure)
        {
            return Result.Failure<IEnumerable<Guid>>(tracksResult.Errors);
        }

        return tracksResult.Value.ToList();
    }

    /// <summary>A radio plays the start track first (if there is one), then similar songs.</summary>
    private async Task<Result<IEnumerable<Guid>>> GetTracksByRadioContextTypeAsync(
        Guid contextExternalId,
        Guid? startTrackId,
        CancellationToken cancellationToken = default)
    {
        Result<RadioTrackIdList> radioResult = await Mediator.Send(
            new GetTrackRadioQuery(contextExternalId),
            cancellationToken);
        if (radioResult.IsFailure)
        {
            return Result.Failure<IEnumerable<Guid>>(radioResult.Errors);
        }

        return startTrackId is null
            ? radioResult.Value.TrackIds.ToList()
            : radioResult.Value.TrackIds.Prepend(startTrackId.Value).Distinct().ToList();
    }

    private async Task<Result<IEnumerable<Guid>>> GetTracksByMixContextTypeAsync(
        Guid contextExternalId,
        CancellationToken cancellationToken = default)
    {
        Result<MixDetails> mixResult = await Mediator.Send(
            new GetMixDetailsQuery(contextExternalId),
            cancellationToken);
        if (mixResult.IsFailure)
        {
            return Result.Failure<IEnumerable<Guid>>(mixResult.Errors);
        }

        Result<IReadOnlyList<TrackSummary>> tracksResult = await Mediator.GetPublishedTracksAsync(
            mixResult.Value.TrackIds, cancellationToken);
        if (tracksResult.IsFailure)
        {
            return Result.Failure<IEnumerable<Guid>>(tracksResult.Errors);
        }

        return tracksResult.Value.Select(t => t.Id).ToList();
    }

    /// <summary>
    /// A search plays the picked song, then the other results sent with it (in their order),
    /// leaving out drafts. The picked song stays first even if it wasn't in the list.
    /// </summary>
    private async Task<Result<IEnumerable<Guid>>> GetTracksBySearchContextTypeAsync(
        Guid startTrackId,
        IReadOnlyList<Guid>? searchTrackIds,
        CancellationToken cancellationToken = default)
    {
        List<Guid> requested = [.. (searchTrackIds ?? []).Prepend(startTrackId).Distinct()];

        Result<TrackList> tracksResult = await Mediator.Send(
            new ListTracksByIdsQuery(requested),
            cancellationToken);
        if (tracksResult.IsFailure)
        {
            return Result.Failure<IEnumerable<Guid>>(tracksResult.Errors);
        }

        var playable = tracksResult.Value.Tracks.Items
            .Where(t => t.Status != TrackStatus.Draft.Value)
            .Select(t => t.Id)
            .ToHashSet();

        // The picked song was already checked to exist; keep it even if the lookup filtered it.
        return requested
            .Where(id => id == startTrackId || playable.Contains(id))
            .ToList();
    }
}
