using System.Security.Cryptography;
using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Primitives;
using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Queries;
using SpotifyClone.Shared.BuildingBlocks.Application.Results;
using SpotifyClone.Shared.Kernel.IDs;
using SpotifyClone.Shared.ModuleRequests.Catalog.Tracks;
using SpotifyClone.Streaming.Application.Abstractions;
using SpotifyClone.Streaming.Application.Abstractions.Clients;
using SpotifyClone.Streaming.Application.Abstractions.Data;
using SpotifyClone.Streaming.Application.Features.Playback.Queries;
using SpotifyClone.Streaming.Domain.Aggregates.PlaybackSessions;
using SpotifyClone.Streaming.Domain.Services;

namespace SpotifyClone.Streaming.Application.Features.Radio.Queries.GetTrackRadio;

internal sealed class GetTrackRadioQueryHandler(
    ICatalogModuleStreamingClient catalogClient,
    IPlaybackHistoryEntryReadService playbackHistoryEntryReadService,
    IStreamingUnitOfWork unit,
    ICurrentUser currentUser)
    : IQueryHandler<GetTrackRadioQuery, RadioTrackIdList>
{
    private const int RadioLength = 50;

    /// <summary>The most similar tracks the radio picks from.</summary>
    private const int MaxCandidates = 300;

    private readonly ICatalogModuleStreamingClient _catalogClient = catalogClient;
    private readonly IPlaybackHistoryEntryReadService _playbackHistoryEntryReadService = playbackHistoryEntryReadService;
    private readonly IStreamingUnitOfWork _unit = unit;
    private readonly ICurrentUser _currentUser = currentUser;

    public async Task<Result<RadioTrackIdList>> Handle(
        GetTrackRadioQuery request,
        CancellationToken cancellationToken)
    {
        Result<IReadOnlyList<SimilarTrackModuleDto>> similarResult = await _catalogClient.FindSimilarTracksAsync(
            request.TrackId, MaxCandidates, cancellationToken);
        if (similarResult.IsFailure)
        {
            return Result.Failure<RadioTrackIdList>(similarResult.Errors);
        }

        IReadOnlyList<SimilarTrackModuleDto> similar = similarResult.Value;

        // All plays count here, so nothing is recent.
        IReadOnlyList<TrackPlaysSummary> plays = await _playbackHistoryEntryReadService.ListMostPlayedTracksAsync(
            [.. similar.Select(t => TrackId.From(t.TrackId))],
            DateTimeOffset.UtcNow,
            MaxCandidates,
            cancellationToken);
        var playsByTrack = plays.ToDictionary(t => t.TrackId, t => t.TotalPlays);

        HashSet<TrackId> justHeard = await GetJustHeardAsync(cancellationToken);

        IReadOnlyList<TrackId> radio = RadioMixer.Mix(
            similar.Select(t => new RadioCandidate(
                TrackId.From(t.TrackId),
                t.MainArtistIds.Count > 0 ? t.MainArtistIds[0] : Guid.Empty,
                t.Score,
                playsByTrack.GetValueOrDefault(t.TrackId),
                justHeard.Contains(TrackId.From(t.TrackId)))),
            RadioLength,
            () => RandomNumberGenerator.GetInt32(int.MaxValue) / (double)int.MaxValue);

        return new RadioTrackIdList([.. radio.Select(id => id.Value)]);
    }

    /// <summary>What the user is listening to now, and what they heard before it in the same session.</summary>
    private async Task<HashSet<TrackId>> GetJustHeardAsync(CancellationToken cancellationToken)
    {
        if (!_currentUser.IsAuthenticated)
        {
            return [];
        }

        PlaybackSession? session = await _unit.PlaybackSessions.GetByUserIdAsync(
            UserId.From(_currentUser.Id), cancellationToken);

        return session is null
            ? []
            : [.. session.Queue.OriginalTracks, .. session.Queue.PreviousTracks];
    }
}
