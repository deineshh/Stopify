using MediatR;
using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Commands;
using SpotifyClone.Shared.BuildingBlocks.Application.Results;
using SpotifyClone.Shared.ModuleRequests.Streaming.Media;
using SpotifyClone.Streaming.Application.Features.Media.Commands.UploadImageAsset;

namespace SpotifyClone.Streaming.Application.ModuleRequests.Media;

internal sealed class UploadImageModuleRequestHandler(
    ISender sender)
    : ICommandHandler<UploadImageModuleRequest, Guid>
{
    private readonly ISender _sender = sender;

    public async Task<Result<Guid>> Handle(
        UploadImageModuleRequest request,
        CancellationToken cancellationToken)
    {
        await using FileStream stream = File.OpenRead(request.FilePath);

        Result<UploadImageAssetCommandResult> result = await _sender.Send(
            new UploadImageAssetCommand(
                Path.GetFileName(request.FilePath),
                stream),
            cancellationToken);

        return result.IsFailure
            ? Result.Failure<Guid>(result.Errors)
            : result.Value.ImageId;
    }
}
