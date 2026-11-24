using MediatR;
using SpotifyClone.Catalog.Application.Errors;
using SpotifyClone.Catalog.Application.Features.Albums.Commands.PublishAlbum;
using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Commands;
using SpotifyClone.Shared.BuildingBlocks.Application.Results;
using SpotifyClone.Shared.ModuleRequests.Catalog.Albums;

namespace SpotifyClone.Catalog.Application.ModuleRequests.Albums;

internal sealed class PublishAlbumModuleRequestHandler(
    ISender sender)
    : ICommandHandler<PublishAlbumModuleRequest>
{
    private readonly ISender _sender = sender;

    public async Task<Result> Handle(
        PublishAlbumModuleRequest request,
        CancellationToken cancellationToken)
    {
        Result<PublishAlbumCommandResult> result = await _sender.Send(
            new PublishAlbumCommand(request.AlbumId, request.ReleaseDate),
            cancellationToken);

        // Publishing is idempotent for other modules: a retry after a lost save must not fail on its own earlier success.
        return result.IsSuccess || result.Errors.All(e => e == AlbumErrors.AlreadyPublished)
            ? Result.Success()
            : Result.Failure(result.Errors);
    }
}
