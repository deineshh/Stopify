using System.Text.Json;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SpotifyClone.Api.Contracts.v1.Ingestion.Imports.Create;
using SpotifyClone.Api.Contracts.v1.Ingestion.Imports.Lookup;
using SpotifyClone.Api.Contracts.v1.Ingestion.Imports.ResolveReferences;
using SpotifyClone.Api.Contracts.v1.Ingestion.Imports.StartPreview;
using SpotifyClone.Api.Mappers;
using SpotifyClone.Ingestion.Application.Features.ImportBatches.Commands.Cancel;
using SpotifyClone.Ingestion.Application.Features.ImportBatches.Commands.Create;
using SpotifyClone.Ingestion.Application.Features.ImportBatches.Commands.PublishAnyway;
using SpotifyClone.Ingestion.Application.Features.ImportBatches.Commands.RetryItem;
using SpotifyClone.Ingestion.Application.Features.ImportBatches.Queries;
using SpotifyClone.Ingestion.Application.Features.ImportBatches.Queries.GetDetails;
using SpotifyClone.Ingestion.Application.Features.ImportBatches.Queries.List;
using SpotifyClone.Ingestion.Application.Features.ImportBatches.Queries.ResolveReferences;
using SpotifyClone.Ingestion.Application.Features.ImportBatches.Queries.SearchAlbums;
using SpotifyClone.Ingestion.Application.Features.ImportBatches.Queries.SearchArtists;
using SpotifyClone.Ingestion.Application.Features.ImportPreviews.Commands.Start;
using SpotifyClone.Ingestion.Application.Features.ImportPreviews.Queries;
using SpotifyClone.Ingestion.Application.Features.ImportPreviews.Queries.Get;
using SpotifyClone.Shared.BuildingBlocks.Application.Auth;
using SpotifyClone.Shared.BuildingBlocks.Application.Pagination;
using SpotifyClone.Shared.BuildingBlocks.Application.Results;

namespace SpotifyClone.Api.Controllers.Ingestion;

[Tags("Ingestion Module")]
[Route("api/v1/imports")]
[Authorize(Roles = UserRoles.Creator)]
public sealed class ImportsController(IMediator mediator)
    : ApiController(mediator)
{
    [EndpointSummary("Start Import Preview")]
    [EndpointDescription("Reads YouTube video and playlist links in the background. The preview fills in row by row; follow it with GET /imports/previews/{{previewId}} or the ImportPreviewUpdated message on /hubs/ingestion.")]
    [ProducesResponseType(typeof(StartImportPreviewResponse), StatusCodes.Status202Accepted)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    [HttpPost("previews")]
    public async Task<ActionResult<StartImportPreviewResponse>> StartPreview(
        [FromBody] StartImportPreviewRequest request,
        CancellationToken cancellationToken = default)
    {
        Result<StartImportPreviewCommandResult> result = await Mediator.Send(
            new StartImportPreviewCommand(request.Urls),
            cancellationToken);
        if (result.IsFailure)
        {
            ProblemDetails problemDetails = ResultToProblemDetailsMapper.MapToProblemDetails(
                result,
                HttpContext);

            return new ObjectResult(problemDetails) { StatusCode = problemDetails.Status };
        }

        return Accepted(new StartImportPreviewResponse(result.Value.PreviewId));
    }

    [EndpointSummary("Get Import Preview")]
    [EndpointDescription("Returns the songs read from the pasted links so far, duplicate warnings and how every artist and album name matches the catalog.")]
    [ProducesResponseType(typeof(ImportPreviewDetails), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    [HttpGet("previews/{previewId:guid}")]
    public async Task<ActionResult<ImportPreviewDetails>> GetPreview(
        [FromRoute] Guid previewId,
        CancellationToken cancellationToken = default)
    {
        Result<ImportPreviewDetails> result = await Mediator.Send(
            new GetImportPreviewQuery(previewId),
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

    [EndpointSummary("Resolve Import References")]
    [EndpointDescription("Matches artist names and album titles against the catalog: matched, close or missing, with candidates the current user may pick.")]
    [ProducesResponseType(typeof(ImportReferenceResolutions), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    [HttpPost("resolutions")]
    public async Task<ActionResult<ImportReferenceResolutions>> ResolveReferences(
        [FromBody] ResolveImportReferencesRequest request,
        CancellationToken cancellationToken = default)
    {
        Result<ImportReferenceResolutions> result = await Mediator.Send(
            new ResolveImportReferencesQuery(request.ArtistNames, request.AlbumTitles),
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

    [EndpointSummary("Search Artists for Import")]
    [EndpointDescription("Artists for the import form's picker, with whether the current user may use each one as a main artist.")]
    [ProducesResponseType(typeof(IReadOnlyList<ImportArtistOption>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    [HttpGet("lookup/artists")]
    public async Task<ActionResult<IReadOnlyList<ImportArtistOption>>> SearchArtists(
        [FromQuery] SearchImportOptionsRequest request,
        CancellationToken cancellationToken = default)
    {
        Result<IReadOnlyList<ImportArtistOption>> result = await Mediator.Send(
            new SearchImportArtistsQuery(request.Query),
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

    [EndpointSummary("Search Albums for Import")]
    [EndpointDescription("Albums for the import form's picker, including the current user's drafts, with whether new songs may be added to each.")]
    [ProducesResponseType(typeof(IReadOnlyList<ImportAlbumOption>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    [HttpGet("lookup/albums")]
    public async Task<ActionResult<IReadOnlyList<ImportAlbumOption>>> SearchAlbums(
        [FromQuery] SearchImportOptionsRequest request,
        CancellationToken cancellationToken = default)
    {
        Result<IReadOnlyList<ImportAlbumOption>> result = await Mediator.Send(
            new SearchImportAlbumsQuery(request.Query),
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

    [EndpointSummary("Create Import")]
    [EndpointDescription("Saves the import form and starts importing in the background: downloads, creates artists, albums and tracks, and publishes each album when its songs are ready.")]
    [ProducesResponseType(typeof(CreateImportBatchResponse), StatusCodes.Status202Accepted)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    [HttpPost]
    public async Task<ActionResult<CreateImportBatchResponse>> Create(
        [FromBody] CreateImportBatchRequest request,
        CancellationToken cancellationToken = default)
    {
        Result<CreateImportBatchCommandResult> result = await Mediator.Send(
            new CreateImportBatchCommand(
                [.. request.Artists.Select(a => new ImportArtistInput(a.Key, a.ExistingArtistId, a.Name))],
                [.. request.Albums.Select(a => new ImportAlbumInput(
                    a.Key,
                    a.ExistingAlbumId,
                    a.Title,
                    a.NewMainArtistKeys,
                    a.CoverImageId,
                    a.CoverSourceUrl))],
                [.. request.Items.Select(i => new ImportItemInput(
                    i.Provider,
                    i.ExternalId,
                    i.Title,
                    i.MainArtistKeys,
                    i.FeaturedArtistKeys,
                    i.AlbumKey,
                    i.IsExplicit,
                    i.GenreIds,
                    i.MoodIds))]),
            cancellationToken);
        if (result.IsFailure)
        {
            ProblemDetails problemDetails = ResultToProblemDetailsMapper.MapToProblemDetails(
                result,
                HttpContext);

            return new ObjectResult(problemDetails) { StatusCode = problemDetails.Status };
        }

        return AcceptedAtAction(
            nameof(GetDetails),
            new { batchId = result.Value.BatchId },
            new CreateImportBatchResponse(result.Value.BatchId));
    }

    [EndpointSummary("List Imports")]
    [EndpointDescription("Returns the current user's imports, newest first, with pagination support. Admins may filter by RequestedBy.")]
    [ProducesResponseType(typeof(IReadOnlyList<ImportBatchSummary>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ImportBatchSummary>>> List(
        [FromQuery] ImportBatchFilterParams filters,
        [FromQuery] PaginationParams pagination,
        CancellationToken cancellationToken = default)
    {
        Result<ImportBatchList> result = await Mediator.Send(
            new ListImportBatchesQuery(filters, pagination),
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
            page = result.Value.Batches.Page,
            pageSize = result.Value.Batches.PageSize,
            hasPreviousPage = result.Value.Batches.HasPreviousPage,
            hasNextPage = result.Value.Batches.HasNextPage,
            totalCount = result.Value.Batches.TotalCount,
        }));

        return Ok(result.Value.Batches.Items);
    }

    [EndpointSummary("Get Import Details")]
    [EndpointDescription("Returns an import with the state of every album and song.")]
    [ProducesResponseType(typeof(ImportBatchDetails), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    [HttpGet("{batchId:guid}")]
    public async Task<ActionResult<ImportBatchDetails>> GetDetails(
        [FromRoute] Guid batchId,
        CancellationToken cancellationToken = default)
    {
        Result<ImportBatchDetails> result = await Mediator.Send(
            new GetImportBatchDetailsQuery(batchId),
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

    [EndpointSummary("Retry Import Song")]
    [EndpointDescription("Starts a failed song over.")]
    [ProducesResponseType(StatusCodes.Status202Accepted)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    [HttpPost("{batchId:guid}/items/{itemId:guid}/retry")]
    public async Task<ActionResult> RetryItem(
        [FromRoute] Guid batchId,
        [FromRoute] Guid itemId,
        CancellationToken cancellationToken = default)
    {
        Result<RetryImportItemCommandResult> result = await Mediator.Send(
            new RetryImportItemCommand(batchId, itemId),
            cancellationToken);
        if (result.IsFailure)
        {
            ProblemDetails problemDetails = ResultToProblemDetailsMapper.MapToProblemDetails(
                result,
                HttpContext);

            return new ObjectResult(problemDetails) { StatusCode = problemDetails.Status };
        }

        return Accepted();
    }

    [EndpointSummary("Publish Import Anyway")]
    [EndpointDescription("Publishes the import's albums without the songs that failed; their draft tracks are deleted.")]
    [ProducesResponseType(StatusCodes.Status202Accepted)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    [HttpPost("{batchId:guid}/publish")]
    public async Task<ActionResult> PublishAnyway(
        [FromRoute] Guid batchId,
        CancellationToken cancellationToken = default)
    {
        Result<PublishImportBatchCommandResult> result = await Mediator.Send(
            new PublishImportBatchCommand(batchId),
            cancellationToken);
        if (result.IsFailure)
        {
            ProblemDetails problemDetails = ResultToProblemDetailsMapper.MapToProblemDetails(
                result,
                HttpContext);

            return new ObjectResult(problemDetails) { StatusCode = problemDetails.Status };
        }

        return Accepted();
    }

    [EndpointSummary("Cancel Import")]
    [EndpointDescription("Cancels an import that has not created anything in the catalog yet.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    [HttpPost("{batchId:guid}/cancel")]
    public async Task<ActionResult> Cancel(
        [FromRoute] Guid batchId,
        CancellationToken cancellationToken = default)
    {
        Result<CancelImportBatchCommandResult> result = await Mediator.Send(
            new CancelImportBatchCommand(batchId),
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
