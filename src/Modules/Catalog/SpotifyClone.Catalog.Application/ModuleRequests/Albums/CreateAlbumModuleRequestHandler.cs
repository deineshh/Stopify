using MediatR;
using SpotifyClone.Catalog.Application.Features.Albums.Commands.Create;
using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Commands;
using SpotifyClone.Shared.BuildingBlocks.Application.Results;
using SpotifyClone.Shared.ModuleRequests.Catalog.Albums;

namespace SpotifyClone.Catalog.Application.ModuleRequests.Albums;

internal sealed class CreateAlbumModuleRequestHandler(
    ISender sender)
    : ICommandHandler<CreateAlbumModuleRequest, Guid>
{
    private readonly ISender _sender = sender;

    public async Task<Result<Guid>> Handle(
        CreateAlbumModuleRequest request,
        CancellationToken cancellationToken)
    {
        Result<CreateAlbumCommandResult> result = await _sender.Send(
            new CreateAlbumCommand(request.Title, request.MainArtistIds),
            cancellationToken);

        return result.IsFailure
            ? Result.Failure<Guid>(result.Errors)
            : result.Value.AlbumId;
    }
}
