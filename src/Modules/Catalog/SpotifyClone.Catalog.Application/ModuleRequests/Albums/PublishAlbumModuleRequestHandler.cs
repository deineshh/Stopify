using MediatR;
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

        return result.IsFailure
            ? Result.Failure(result.Errors)
            : Result.Success();
    }
}
