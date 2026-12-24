using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Commands;
using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Primitives;
using SpotifyClone.Shared.BuildingBlocks.Application.Results;
using SpotifyClone.Shared.Kernel.IDs;
using SpotifyClone.Streaming.Application.Abstractions;
using SpotifyClone.Streaming.Application.Errors;
using SpotifyClone.Streaming.Domain.Aggregates.PlaybackSessions;

namespace SpotifyClone.Streaming.Application.Features.Playback.Commands.AddTracksToQueue;

internal sealed class AddTracksToPlaybackQueueCommandHandler(
    IStreamingUnitOfWork unit,
    ICurrentUser currentUser)
    : ICommandHandler<AddTracksToPlaybackQueueCommand, AddTracksToPlaybackQueueCommandResult>
{
    private readonly IStreamingUnitOfWork _unit = unit;
    private readonly ICurrentUser _currentUser = currentUser;

    public async Task<Result<AddTracksToPlaybackQueueCommandResult>> Handle(
        AddTracksToPlaybackQueueCommand request,
        CancellationToken cancellationToken)
    {
        if (!_currentUser.IsAuthenticated)
        {
            return Result.Failure<AddTracksToPlaybackQueueCommandResult>(PlaybackErrors.NotLoggedIn);
        }

        PlaybackSession? session = await _unit.PlaybackSessions.GetByUserIdAsync(
            UserId.From(_currentUser.Id), cancellationToken);
        if (session is null)
        {
            return Result.Failure<AddTracksToPlaybackQueueCommandResult>(PlaybackErrors.SessionNotFound);
        }

        session.AddTracksToQueue(request.TrackIds.Select(id => TrackId.From(id)));

        await _unit.PlaybackSessions.SaveAsync(session, cancellationToken);

        return new AddTracksToPlaybackQueueCommandResult();
    }
}
