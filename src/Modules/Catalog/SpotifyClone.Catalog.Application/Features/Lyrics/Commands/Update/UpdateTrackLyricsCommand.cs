using SpotifyClone.Catalog.Application.Abstractions;
using SpotifyClone.Catalog.Application.Models;

namespace SpotifyClone.Catalog.Application.Features.Lyrics.Commands.Update;

public sealed record UpdateTrackLyricsCommand(
    Guid TrackId,
    IEnumerable<LyricsLineDetails> Lines)
    : ICatalogPersistentCommand<UpdateTrackLyricsCommandResult>;
