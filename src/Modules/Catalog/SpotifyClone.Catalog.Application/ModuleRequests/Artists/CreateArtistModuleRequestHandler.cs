using MediatR;
using SpotifyClone.Catalog.Application.Features.Artists.Commands.Create;
using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Commands;
using SpotifyClone.Shared.BuildingBlocks.Application.Results;
using SpotifyClone.Shared.ModuleRequests.Catalog.Artists;

namespace SpotifyClone.Catalog.Application.ModuleRequests.Artists;

/// <summary>Lets other modules create an artist through Catalog's own command and rules.</summary>
internal sealed class CreateArtistModuleRequestHandler(
    ISender sender)
    : ICommandHandler<CreateArtistModuleRequest, Guid>
{
    private readonly ISender _sender = sender;

    public async Task<Result<Guid>> Handle(
        CreateArtistModuleRequest request,
        CancellationToken cancellationToken)
    {
        Result<CreateArtistCommandResult> result = await _sender.Send(
            new CreateArtistCommand(request.Name),
            cancellationToken);

        return result.IsFailure
            ? Result.Failure<Guid>(result.Errors)
            : result.Value.ArtistId;
    }
}
