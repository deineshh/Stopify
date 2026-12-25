using SpotifyClone.Catalog.Application.Models;

namespace SpotifyClone.Catalog.Application.Features.Lyrics.Queries;

/// <param name="Provider">Where the lyrics were found by themselves; null when a person wrote them.</param>
public sealed record TrackLyricsDetails(
    Guid TrackId,
    bool IsSynced,
    string? Provider,
    IEnumerable<LyricsLineDetails> Lines);
