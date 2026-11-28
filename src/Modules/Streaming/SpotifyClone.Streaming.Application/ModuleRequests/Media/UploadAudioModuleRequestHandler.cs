using MediatR;
using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Commands;
using SpotifyClone.Shared.BuildingBlocks.Application.Results;
using SpotifyClone.Shared.ModuleRequests.Streaming.Media;
using SpotifyClone.Streaming.Application.Features.Media.Commands.UploadAudioAsset;

namespace SpotifyClone.Streaming.Application.ModuleRequests.Media;

/// <summary>Lets other modules hand a local audio file to Streaming's normal upload pipeline.</summary>
internal sealed class UploadAudioModuleRequestHandler(
    ISender sender)
    : ICommandHandler<UploadAudioModuleRequest, Guid>
{
    private readonly ISender _sender = sender;

    public async Task<Result<Guid>> Handle(
        UploadAudioModuleRequest request,
        CancellationToken cancellationToken)
    {
        await using FileStream stream = File.OpenRead(request.FilePath);

        Result<UploadAudioAssetCommandResult> result = await _sender.Send(
            new UploadAudioAssetCommand(
                Path.GetFileName(request.FilePath),
                stream,
                request.TrackId),
            cancellationToken);

        return result.IsFailure
            ? Result.Failure<Guid>(result.Errors)
            : result.Value.AudioId;
    }
}
