using MediatR;
using SpotifyClone.Catalog.Application.Features.Tracks.Commands.Delete;
using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Commands;
using SpotifyClone.Shared.BuildingBlocks.Application.Results;
using SpotifyClone.Shared.ModuleRequests.Catalog.Tracks;

namespace SpotifyClone.Catalog.Application.ModuleRequests.Tracks;

internal sealed class DeleteTrackModuleRequestHandler(
    ISender sender)
    : ICommandHandler<DeleteTrackModuleRequest>
{
    private readonly ISender _sender = sender;

    public async Task<Result> Handle(
        DeleteTrackModuleRequest request,
        CancellationToken cancellationToken)
    {
        Result<DeleteTrackCommandResult> result = await _sender.Send(
            new DeleteTrackCommand(request.TrackId),
            cancellationToken);

        return result.IsFailure
            ? Result.Failure(result.Errors)
            : Result.Success();
    }
}
