using MediatR;
using SpotifyClone.Catalog.Application.Features.Tracks.Commands.Create;
using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Commands;
using SpotifyClone.Shared.BuildingBlocks.Application.Results;
using SpotifyClone.Shared.ModuleRequests.Catalog.Tracks;

namespace SpotifyClone.Catalog.Application.ModuleRequests.Tracks;

internal sealed class CreateTrackModuleRequestHandler(
    ISender sender)
    : ICommandHandler<CreateTrackModuleRequest, Guid>
{
    private readonly ISender _sender = sender;

    public async Task<Result<Guid>> Handle(
        CreateTrackModuleRequest request,
        CancellationToken cancellationToken)
    {
        Result<CreateTrackCommandResult> result = await _sender.Send(
            new CreateTrackCommand(
                request.Title,
                request.IsExplicit,
                request.AlbumId,
                request.MainArtistIds,
                request.FeaturedArtistIds,
                request.GenreIds,
                request.MoodIds),
            cancellationToken);

        return result.IsFailure
            ? Result.Failure<Guid>(result.Errors)
            : result.Value.TrackId;
    }
}
