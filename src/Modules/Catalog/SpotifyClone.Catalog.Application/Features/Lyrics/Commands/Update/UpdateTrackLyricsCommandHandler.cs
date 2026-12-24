using SpotifyClone.Catalog.Application.Abstractions;
using SpotifyClone.Catalog.Application.Errors;
using SpotifyClone.Catalog.Domain.Aggregates.Artists;
using SpotifyClone.Catalog.Domain.Aggregates.Lyrics;
using SpotifyClone.Catalog.Domain.Aggregates.Lyrics.ValueObjects;
using SpotifyClone.Catalog.Domain.Aggregates.Tracks;
using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Commands;
using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Primitives;
using SpotifyClone.Shared.BuildingBlocks.Application.Auth;
using SpotifyClone.Shared.BuildingBlocks.Application.Results;
using SpotifyClone.Shared.Kernel.IDs;

namespace SpotifyClone.Catalog.Application.Features.Lyrics.Commands.Update;

/// <summary>Adds the lyrics of a track, or replaces the ones it has.</summary>
internal sealed class UpdateTrackLyricsCommandHandler(
    ICatalogUnitOfWork unit,
    ICurrentUser currentUser)
    : ICommandHandler<UpdateTrackLyricsCommand, UpdateTrackLyricsCommandResult>
{
    private readonly ICatalogUnitOfWork _unit = unit;
    private readonly ICurrentUser _currentUser = currentUser;

    public async Task<Result<UpdateTrackLyricsCommandResult>> Handle(
        UpdateTrackLyricsCommand request,
        CancellationToken cancellationToken)
    {
        Track? track = await _unit.Tracks.GetByIdAsync(
            TrackId.From(request.TrackId),
            cancellationToken);
        if (track is null)
        {
            return Result.Failure<UpdateTrackLyricsCommandResult>(TrackErrors.NotFound);
        }

        IEnumerable<Artist> artists = await _unit.Artists.GetAllByIdsAsync(
            track.MainArtists,
            cancellationToken);

        if ((!_currentUser.IsAuthenticated || artists.Any(a => a.OwnerId?.Value != _currentUser.Id)) &&
            !_currentUser.IsInRole(UserRoles.Admin))
        {
            return Result.Failure<UpdateTrackLyricsCommandResult>(TrackErrors.NotOwned);
        }

        List<LyricsLine> lines = [.. request.Lines.Select(l => new LyricsLine(l.Text, l.StartMs))];

        TrackLyrics? lyrics = await _unit.Lyrics.GetByTrackIdAsync(track.Id, cancellationToken);
        if (lyrics is null)
        {
            await _unit.Lyrics.AddAsync(TrackLyrics.Create(track.Id, lines), cancellationToken);
        }
        else
        {
            lyrics.ReplaceLines(lines);
        }

        return new UpdateTrackLyricsCommandResult();
    }
}
