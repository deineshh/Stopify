using MediatR;
using SpotifyClone.Catalog.Application.Features.Albums.Commands.UnpublishAlbum;
using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Commands;
using SpotifyClone.Shared.BuildingBlocks.Application.Results;
using SpotifyClone.Shared.ModuleRequests.Catalog.Albums;

namespace SpotifyClone.Catalog.Application.ModuleRequests.Albums;

internal sealed class UnpublishAlbumModuleRequestHandler(
    ISender sender)
    : ICommandHandler<UnpublishAlbumModuleRequest>
{
    private readonly ISender _sender = sender;

    public async Task<Result> Handle(
        UnpublishAlbumModuleRequest request,
        CancellationToken cancellationToken)
    {
        Result<UnpublishAlbumCommandResult> result = await _sender.Send(
            new UnpublishAlbumCommand(request.AlbumId),
            cancellationToken);

        return result.IsFailure
            ? Result.Failure(result.Errors)
            : Result.Success();
    }
}
