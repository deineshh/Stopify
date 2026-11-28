using MediatR;
using SpotifyClone.Catalog.Application.Features.Albums.Commands.LinkNewCover;
using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Commands;
using SpotifyClone.Shared.BuildingBlocks.Application.Results;
using SpotifyClone.Shared.ModuleRequests.Catalog.Albums;

namespace SpotifyClone.Catalog.Application.ModuleRequests.Albums;

internal sealed class LinkAlbumCoverModuleRequestHandler(
    ISender sender)
    : ICommandHandler<LinkAlbumCoverModuleRequest>
{
    private readonly ISender _sender = sender;

    public async Task<Result> Handle(
        LinkAlbumCoverModuleRequest request,
        CancellationToken cancellationToken)
    {
        Result<LinkNewCoverToAlbumCommandResult> result = await _sender.Send(
            new LinkNewCoverToAlbumCommand(
                request.AlbumId,
                request.ImageId,
                request.ImageWidth,
                request.ImageHeight,
                request.ImageFileType,
                request.ImageSizeInBytes),
            cancellationToken);

        return result.IsFailure
            ? Result.Failure(result.Errors)
            : Result.Success();
    }
}
