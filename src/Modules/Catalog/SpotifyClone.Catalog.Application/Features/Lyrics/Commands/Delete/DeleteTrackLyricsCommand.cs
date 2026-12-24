using SpotifyClone.Catalog.Application.Abstractions;

namespace SpotifyClone.Catalog.Application.Features.Lyrics.Commands.Delete;

public sealed record DeleteTrackLyricsCommand(
    Guid TrackId)
    : ICatalogPersistentCommand<DeleteTrackLyricsCommandResult>;
