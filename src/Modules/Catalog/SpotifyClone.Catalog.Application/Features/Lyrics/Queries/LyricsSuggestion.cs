using SpotifyClone.Catalog.Application.Models;

namespace SpotifyClone.Catalog.Application.Features.Lyrics.Queries;

/// <summary>Lyrics somebody could save for a track, and where they are from.</summary>
public sealed record LyricsSuggestion(
    bool IsSynced,
    string Provider,
    IEnumerable<LyricsLineDetails> Lines);
