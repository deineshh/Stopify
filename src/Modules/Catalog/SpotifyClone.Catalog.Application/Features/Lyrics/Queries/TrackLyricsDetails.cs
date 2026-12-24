using SpotifyClone.Catalog.Application.Models;

namespace SpotifyClone.Catalog.Application.Features.Lyrics.Queries;

public sealed record TrackLyricsDetails(
    Guid TrackId,
    bool IsSynced,
    IEnumerable<LyricsLineDetails> Lines);
