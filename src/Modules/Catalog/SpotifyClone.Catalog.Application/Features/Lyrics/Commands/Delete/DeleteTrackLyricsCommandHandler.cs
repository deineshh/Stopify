using SpotifyClone.Catalog.Application.Abstractions;
using SpotifyClone.Catalog.Application.Errors;
using SpotifyClone.Catalog.Application.Extensions;
using SpotifyClone.Catalog.Domain.Aggregates.Artists;
using SpotifyClone.Catalog.Domain.Aggregates.Lyrics;
using SpotifyClone.Catalog.Domain.Aggregates.Tracks;
using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Commands;
using SpotifyClone.Shared.BuildingBlocks.Application.Abstractions.Primitives;
using SpotifyClone.Shared.BuildingBlocks.Application.Results;
using SpotifyClone.Shared.Kernel.IDs;

namespace SpotifyClone.Catalog.Application.Features.Lyrics.Commands.Delete;

/// <summary>
/// Succeeds for a track without lyrics too: either way it has none now. Lyrics somebody took away
/// don't come back by themselves.
/// </summary>
internal sealed class DeleteTrackLyricsCommandHandler(
    ICatalogUnitOfWork unit,
    ICurrentUser currentUser)
    : ICommandHandler<DeleteTrackLyricsCommand, DeleteTrackLyricsCommandResult>
{
    private readonly ICatalogUnitOfWork _unit = unit;
    private readonly ICurrentUser _currentUser = currentUser;

    public async Task<Result<DeleteTrackLyricsCommandResult>> Handle(
        DeleteTrackLyricsCommand request,
        CancellationToken cancellationToken)
    {
        Track? track = await _unit.Tracks.GetByIdAsync(
            TrackId.From(request.TrackId),
            cancellationToken);
        if (track is null)
        {
            return Result.Failure<DeleteTrackLyricsCommandResult>(TrackErrors.NotFound);
        }

        IEnumerable<Artist> artists = await _unit.Artists.GetAllByIdsAsync(
            track.MainArtists,
            cancellationToken);

        if (!_currentUser.CanManage(track.MainArtists, artists))
        {
            return Result.Failure<DeleteTrackLyricsCommandResult>(TrackErrors.NotOwned);
        }

        TrackLyrics? lyrics = await _unit.Lyrics.GetByTrackIdAsync(track.Id, cancellationToken);
        if (lyrics is not null)
        {
            await _unit.Lyrics.DeleteAsync(lyrics, cancellationToken);

            LyricsSearch search = await _unit.LyricsSearches.GetOrAddAsync(track.Id, cancellationToken);
            search.Stop();
        }

        return new DeleteTrackLyricsCommandResult();
    }
}
