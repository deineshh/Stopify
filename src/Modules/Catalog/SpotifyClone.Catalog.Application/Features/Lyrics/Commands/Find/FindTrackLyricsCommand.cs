using SpotifyClone.Catalog.Application.Abstractions;

namespace SpotifyClone.Catalog.Application.Features.Lyrics.Commands.Find;

public sealed record FindTrackLyricsCommand(
    Guid TrackId)
    : ICatalogPersistentCommand<FindTrackLyricsCommandResult>;
