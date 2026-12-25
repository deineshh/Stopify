using Microsoft.Extensions.Logging;
using SpotifyClone.Catalog.Application.Abstractions;
using SpotifyClone.Catalog.Application.Abstractions.Data;
using SpotifyClone.Catalog.Application.Abstractions.Providers;
using SpotifyClone.Catalog.Application.Abstractions.Providers.Models;
using SpotifyClone.Catalog.Application.Errors;
using SpotifyClone.Catalog.Application.Extensions;
using SpotifyClone.Catalog.Application.Features.Tracks.Queries;
using SpotifyClone.Catalog.Application.Services;
using SpotifyClone.Catalog.Domain.Aggregates.Lyrics;
using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Commands;
using SpotifyClone.Shared.BuildingBlocks.Application.Results;
using SpotifyClone.Shared.Kernel.IDs;

namespace SpotifyClone.Catalog.Application.Features.Lyrics.Commands.Find;

/// <summary>
/// Looks for the lyrics of a track that has none, and adds them or remembers when to look again.
/// Never touches lyrics a track already has.
/// </summary>
internal sealed class FindTrackLyricsCommandHandler(
    ICatalogUnitOfWork unit,
    ITrackReadService trackReadService,
    TrackLyricsFinder lyricsFinder,
    ILogger<FindTrackLyricsCommandHandler> logger)
    : ICommandHandler<FindTrackLyricsCommand, FindTrackLyricsCommandResult>
{
    private readonly ICatalogUnitOfWork _unit = unit;
    private readonly ITrackReadService _trackReadService = trackReadService;
    private readonly TrackLyricsFinder _lyricsFinder = lyricsFinder;
    private readonly ILogger<FindTrackLyricsCommandHandler> _logger = logger;

    public async Task<Result<FindTrackLyricsCommandResult>> Handle(
        FindTrackLyricsCommand request,
        CancellationToken cancellationToken)
    {
        var trackId = TrackId.From(request.TrackId);

        TrackDetails? track = await _trackReadService.GetDetailsAsync(trackId, cancellationToken);
        if (track is null)
        {
            return Result.Failure<FindTrackLyricsCommandResult>(TrackErrors.NotFound);
        }

        TrackLyrics? lyrics = await _unit.Lyrics.GetByTrackIdAsync(trackId, cancellationToken);
        if (lyrics is not null)
        {
            return new FindTrackLyricsCommandResult(LyricsSearchOutcome.Found);
        }

        return new FindTrackLyricsCommandResult(await FindAsync(trackId, track, cancellationToken));
    }

    private async Task<LyricsSearchOutcome> FindAsync(
        TrackId trackId,
        TrackDetails track,
        CancellationToken cancellationToken)
    {
        FoundLyrics? found;
        try
        {
            found = await _lyricsFinder.FindAsync(track, cancellationToken);
        }
        catch (LyricsProviderUnavailableException ex)
        {
            _logger.LogWarning(ex, "The lyrics of track {TrackId} could not be looked up", track.Id);

            LyricsSearch postponed = await _unit.LyricsSearches.GetOrAddAsync(trackId, cancellationToken);
            postponed.Postpone();

            return LyricsSearchOutcome.ProviderUnavailable;
        }

        if (found is { IsInstrumental: false })
        {
            await _unit.Lyrics.AddAsync(
                TrackLyrics.Create(trackId, found.Lines, found.Provider),
                cancellationToken);

            return LyricsSearchOutcome.Found;
        }

        LyricsSearch search = await _unit.LyricsSearches.GetOrAddAsync(trackId, cancellationToken);
        if (found is null)
        {
            search.MarkAsNotFound();
        }
        else
        {
            search.Stop();
        }

        return LyricsSearchOutcome.NotFound;
    }
}
