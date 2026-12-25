using System.Diagnostics;
using MediatR;
using Microsoft.Extensions.Logging;
using SpotifyClone.Catalog.Application.Abstractions.Data;
using SpotifyClone.Catalog.Application.Features.Lyrics.Commands.Find;
using SpotifyClone.Shared.BuildingBlocks.Application.Results;

namespace SpotifyClone.Catalog.Application.Jobs;

/// <summary>
/// Looks for the lyrics of released tracks that have none, a few at a time and with pauses: the
/// provider is free for everyone. New tracks go first, and a big library takes a few hours.
/// </summary>
public sealed class FindMissingLyricsJob(
    ITrackLyricsReadService trackLyricsReadService,
    ISender sender,
    ILogger<FindMissingLyricsJob> logger)
{
    private const int MaxTracks = 20;

    private static readonly TimeSpan _pause = TimeSpan.FromSeconds(1);

    /// <summary>The next run comes a minute later, and the last search needs time to finish too.</summary>
    private static readonly TimeSpan _maxDuration = TimeSpan.FromSeconds(40);

    private readonly ITrackLyricsReadService _trackLyricsReadService = trackLyricsReadService;
    private readonly ISender _sender = sender;
    private readonly ILogger<FindMissingLyricsJob> _logger = logger;

    public async Task ProcessAsync(
        CancellationToken cancellationToken = default)
    {
        var stopwatch = Stopwatch.StartNew();
        int searched = 0;
        int found = 0;

        IReadOnlyList<Guid> trackIds = await _trackLyricsReadService.ListTracksToSearchAsync(
            MaxTracks,
            cancellationToken);

        foreach (Guid trackId in trackIds)
        {
            if (stopwatch.Elapsed > _maxDuration)
            {
                break;
            }

            if (searched > 0)
            {
                await Task.Delay(_pause, cancellationToken);
            }

            Result<FindTrackLyricsCommandResult> result = await _sender.Send(
                new FindTrackLyricsCommand(trackId),
                cancellationToken);
            searched++;

            if (result.IsFailure)
            {
                _logger.LogWarning(
                    "The search for the lyrics of track {TrackId} failed: {Error}",
                    trackId,
                    string.Join(" ", result.Errors.Select(e => e.Description)));
                continue;
            }

            if (result.Value.Outcome == LyricsSearchOutcome.ProviderUnavailable)
            {
                // The others would have the same problem: the next run tries them.
                break;
            }

            found += result.Value.Outcome == LyricsSearchOutcome.Found ? 1 : 0;
        }

        if (searched > 0)
        {
            _logger.LogInformation("Found the lyrics of {Found} of {Searched} tracks", found, searched);
        }
    }
}
