using Microsoft.Extensions.Logging;
using SpotifyClone.Catalog.Application.Abstractions.Data;
using SpotifyClone.Catalog.Application.Abstractions.Providers;
using SpotifyClone.Catalog.Application.Abstractions.Providers.Models;
using SpotifyClone.Catalog.Application.Errors;
using SpotifyClone.Catalog.Application.Extensions;
using SpotifyClone.Catalog.Application.Features.Tracks.Queries;
using SpotifyClone.Catalog.Application.Models;
using SpotifyClone.Catalog.Application.Services;
using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Primitives;
using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Queries;
using SpotifyClone.Shared.BuildingBlocks.Application.Results;
using SpotifyClone.Shared.Kernel.IDs;

namespace SpotifyClone.Catalog.Application.Features.Lyrics.Queries.Suggest;

/// <summary>
/// Looks for the lyrics of a track without saving them, so that the person who can edit them
/// decides. Works for tracks that aren't published yet too.
/// </summary>
internal sealed class SuggestTrackLyricsQueryHandler(
    ITrackReadService trackReadService,
    TrackLyricsFinder lyricsFinder,
    ICurrentUser currentUser,
    ILogger<SuggestTrackLyricsQueryHandler> logger)
    : IQueryHandler<SuggestTrackLyricsQuery, LyricsSuggestion>
{
    private readonly ITrackReadService _trackReadService = trackReadService;
    private readonly TrackLyricsFinder _lyricsFinder = lyricsFinder;
    private readonly ICurrentUser _currentUser = currentUser;
    private readonly ILogger<SuggestTrackLyricsQueryHandler> _logger = logger;

    public async Task<Result<LyricsSuggestion>> Handle(
        SuggestTrackLyricsQuery request,
        CancellationToken cancellationToken)
    {
        TrackDetails? track = await _trackReadService.GetDetailsAsync(
            TrackId.From(request.TrackId),
            cancellationToken);
        if (track is null)
        {
            return Result.Failure<LyricsSuggestion>(TrackErrors.NotFound);
        }

        if (!_currentUser.CanManage(track.MainArtists))
        {
            return Result.Failure<LyricsSuggestion>(TrackErrors.NotOwned);
        }

        FoundLyrics? found;
        try
        {
            found = await _lyricsFinder.FindAsync(track, cancellationToken);
        }
        catch (LyricsProviderUnavailableException ex)
        {
            _logger.LogWarning(ex, "Lyrics for track {TrackId} could not be suggested", track.Id);
            return Result.Failure<LyricsSuggestion>(LyricsErrors.ProviderUnavailable);
        }

        if (found is null || found.IsInstrumental)
        {
            return Result.Failure<LyricsSuggestion>(LyricsErrors.NotFound);
        }

        return new LyricsSuggestion(
            found.Lines[0].StartMs is not null,
            found.Provider,
            [.. found.Lines.Select(l => new LyricsLineDetails(l.Text, l.StartMs))]);
    }
}
